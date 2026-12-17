using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Waybill.Application.Common;
using Waybill.Application.Common.Events;
using Waybill.Application.Shipments;
using Waybill.Domain.Shipments.Events;
using Waybill.Infrastructure.Tests.Support;

namespace Waybill.Infrastructure.Tests.Persistence;

public sealed class UnitOfWorkTests(PostgresFixture postgres)
{
    private readonly RecordingDispatcher _dispatcher = new();

    [Fact]
    public async Task Saving_outside_a_transaction_commits_and_then_dispatches()
    {
        await using var system = await StartAsync();
        var shipment = TestData.ShipmentWithTwoParcels();
        shipment.Confirm(TestData.Now);

        await system.InScopeAsync(async provider =>
        {
            provider.GetRequiredService<IShipmentRepository>().Add(shipment);
            await provider
                .GetRequiredService<IUnitOfWork>()
                .SaveChangesAsync(CancellationToken.None);
        });

        _dispatcher
            .Dispatched.Should()
            .ContainSingle()
            .Which.Should()
            .BeOfType<ShipmentConfirmed>();
        shipment.DomainEvents.Should().BeEmpty("dispatched events are taken off the aggregate");
        (await system.QueryAsync(db => db.Shipments.CountAsync())).Should().Be(1);
    }

    [Fact]
    public async Task Inside_a_transaction_the_events_wait_for_the_commit()
    {
        await using var system = await StartAsync();
        var shipment = TestData.ShipmentWithTwoParcels();
        shipment.Confirm(TestData.Now);

        await system.InScopeAsync(async provider =>
        {
            var unitOfWork = provider.GetRequiredService<IUnitOfWork>();
            await using var transaction = await unitOfWork.BeginTransactionAsync(
                CancellationToken.None
            );
            provider.GetRequiredService<IShipmentRepository>().Add(shipment);
            await unitOfWork.SaveChangesAsync(CancellationToken.None);
            _dispatcher.Dispatched.Should().BeEmpty();

            await transaction.CommitAsync(CancellationToken.None);
        });

        _dispatcher.Dispatched.Should().ContainSingle();
        (await system.QueryAsync(db => db.Shipments.CountAsync())).Should().Be(1);
    }

    [Fact]
    public async Task A_transaction_that_is_not_committed_saves_and_dispatches_nothing()
    {
        await using var system = await StartAsync();
        var shipment = TestData.ShipmentWithTwoParcels();
        shipment.Confirm(TestData.Now);

        await system.InScopeAsync(async provider =>
        {
            var unitOfWork = provider.GetRequiredService<IUnitOfWork>();
            await using var transaction = await unitOfWork.BeginTransactionAsync(
                CancellationToken.None
            );
            provider.GetRequiredService<IShipmentRepository>().Add(shipment);
            await unitOfWork.SaveChangesAsync(CancellationToken.None);
        });

        _dispatcher.Dispatched.Should().BeEmpty();
        (await system.QueryAsync(db => db.Shipments.CountAsync())).Should().Be(0);
    }

    private Task<TestSystem> StartAsync() =>
        TestSystem.StartAsync(postgres, services =>
            services.Replace(ServiceDescriptor.Singleton<IDomainEventDispatcher>(_dispatcher))
        );
}
