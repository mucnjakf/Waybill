using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.Infrastructure.Tests.Support;
using Waybill.Notifications.Application;
using Waybill.Shipments.Application;
using Waybill.Shipments.Domain.Events;
using Waybill.Shipments.Infrastructure.Persistence;
using Waybill.Tracking.Domain;

namespace Waybill.Infrastructure.Tests.Persistence;

/// <summary>
/// The outbox unit of work every context saves through stores the events of a change in the outbox,
/// in the change's transaction, and the consumers receive them once it is committed. Shipments' unit
/// of work is used, with a confirmed shipment as the change: its <see cref="ShipmentConfirmed"/> event
/// starts the timeline.
/// </summary>
public sealed class UnitOfWorkTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Saving_outside_a_transaction_commits_and_then_delivers_the_events()
    {
        await using var system = await StartAsync();
        var shipment = TestData.ShipmentWithTwoParcels();
        shipment.Confirm(TestData.Now);

        await system.InScopeAsync(async provider =>
        {
            provider.GetRequiredService<IShipmentRepository>().Add(shipment);
            await provider
                .GetRequiredService<IShipmentsUnitOfWork>()
                .SaveChangesAsync(CancellationToken.None);
        });

        shipment.DomainEvents.Should().BeEmpty("published events are taken off the aggregate");
        (await system.QueryAsync(db => db.Shipments.CountAsync())).Should().Be(1);
        (await TimelineAsync(system)).Should().Equal(TrackingEventType.Booked);
    }

    [Fact]
    public async Task Inside_a_transaction_the_events_wait_for_the_commit()
    {
        await using var system = await StartAsync();
        var shipment = TestData.ShipmentWithTwoParcels();
        shipment.Confirm(TestData.Now);

        await system.InScopeAsync(async provider =>
        {
            var unitOfWork = OutboxUnitOfWork(provider);
            await using var transaction = await unitOfWork.BeginTransactionAsync(
                CancellationToken.None
            );
            provider.GetRequiredService<IShipmentRepository>().Add(shipment);
            await unitOfWork.SaveChangesAsync(CancellationToken.None);
            shipment.DomainEvents.Should().ContainSingle("events are published at the commit");

            await transaction.CommitAsync(CancellationToken.None);
        });

        shipment.DomainEvents.Should().BeEmpty();
        (await TimelineAsync(system)).Should().Equal(TrackingEventType.Booked);
    }

    [Fact]
    public async Task A_transaction_that_is_not_committed_saves_and_delivers_nothing()
    {
        await using var system = await StartAsync();
        var shipment = TestData.ShipmentWithTwoParcels();
        shipment.Confirm(TestData.Now);

        var session = await system.TrackAsync(async provider =>
        {
            var unitOfWork = OutboxUnitOfWork(provider);
            await using var transaction = await unitOfWork.BeginTransactionAsync(
                CancellationToken.None
            );
            provider.GetRequiredService<IShipmentRepository>().Add(shipment);
            await unitOfWork.SaveChangesAsync(CancellationToken.None);
        });

        session.Executed.Envelopes().Should().BeEmpty();
        (await system.QueryAsync(db => db.Shipments.CountAsync())).Should().Be(0);
        (await system.QueryTrackingAsync(db => db.TrackingEvents.CountAsync())).Should().Be(0);
    }

    /// <summary>Shipments' unit of work, as the building block that opens explicit transactions.</summary>
    private static OutboxUnitOfWork<ShipmentsDbContext> OutboxUnitOfWork(
        IServiceProvider provider
    ) => (OutboxUnitOfWork<ShipmentsDbContext>)provider.GetRequiredService<IShipmentsUnitOfWork>();

    private Task<TestSystem> StartAsync() =>
        TestSystem.StartAsync(postgres, services =>
            services.Replace(
                ServiceDescriptor.Scoped<INotificationProvider, FakeNotificationProvider>()
            )
        );

    private static Task<List<TrackingEventType>> TimelineAsync(TestSystem system) =>
        system.QueryTrackingAsync(db => db.TrackingEvents.Select(e => e.Type).ToListAsync());
}
