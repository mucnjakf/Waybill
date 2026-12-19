using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Waybill.Billing.Application;
using Waybill.BuildingBlocks.Application;
using Waybill.BuildingBlocks.Infrastructure.Providers;
using Waybill.Delivery.Application;
using Waybill.Delivery.Contracts;
using Waybill.Delivery.Domain;
using Waybill.Delivery.Infrastructure.Persistence;
using Waybill.Infrastructure.Tests.Persistence;
using Waybill.Infrastructure.Tests.Support;
using Waybill.Notifications.Application;
using Waybill.SharedKernel;
using Waybill.Shipments.Application;
using Waybill.Shipments.Domain;
using Wolverine.Runtime;
using Wolverine.Transports;

namespace Waybill.Infrastructure.Tests.Flows;

/// <summary>
/// A cancellation asks Delivery over the broker and waits for the answer. What happens when there is
/// none in time, and when the client repeats the request.
/// </summary>
public sealed class CancellationTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly Uri CancelPickupQueue = new(
        $"rabbitmq://queue/{typeof(CancelPickup).FullName}"
    );

    private TestSystem _system = null!;

    private PickupSlot _slot = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private IListeningAgent DeliveryListener =>
        _system
            .Services.GetRequiredService<IWolverineRuntime>()
            .Endpoints.FindListeningAgent(CancelPickupQueue)!;

    private SlowDelivery Delivery => _system.Services.GetRequiredService<SlowDelivery>();

    public async ValueTask InitializeAsync()
    {
        _system = await TestSystem.StartAsync(postgres, services =>
        {
            services.Replace(ServiceDescriptor.Scoped<IPaymentProvider, FakePaymentProvider>());
            services.Replace(
                ServiceDescriptor.Scoped<INotificationProvider, FakeNotificationProvider>()
            );
            services.AddSingleton<SlowDelivery>();
            services.AddScoped<DeliveryUnitOfWork>();
            services.Replace(
                ServiceDescriptor.Scoped<IDeliveryUnitOfWork, SlowDeliveryUnitOfWork>()
            );
        });
        _slot = await RoundTripTests.FirstSenderSlotAsync(_system);
    }

    public ValueTask DisposeAsync() => _system.DisposeAsync();

    [Fact]
    public async Task A_request_that_delivery_did_not_get_in_time_fails_and_is_never_carried_out()
    {
        var shipment = await ConfirmedShipmentAsync();
        var later = await ConfirmedShipmentAsync();
        await DeliveryListener.StopAndDrainAsync();

        await ShouldBeUnavailableAsync(shipment);

        await DeliveryListener.StartAsync();
        (await CancelAsync(later) is Shipment).Should().BeTrue("Delivery is back");
        (await DeliveryStatusAsync(shipment)).Should().Be(DeliveryStatus.AwaitingPickup);
        (await ShipmentStatusAsync(shipment)).Should().Be(ShipmentStatus.Confirmed);
    }

    [Fact]
    public async Task Delivery_learns_until_when_the_answer_is_waited_for()
    {
        var shipment = await ConfirmedShipmentAsync();
        var before = DateTimeOffset.UtcNow;

        var session = await _system.TrackAsync(provider =>
            provider.GetRequiredService<CancelShipment>().ExecuteAsync(shipment, Cancellation)
        );

        session
            .Received.SingleMessage<CancelPickup>()
            .ValidUntil.Should()
            .BeOnOrAfter(before + ProviderResilience.TotalTimeout)
            .And.BeOnOrBefore(DateTimeOffset.UtcNow + ProviderResilience.TotalTimeout);
    }

    [Fact]
    public async Task A_pickup_that_was_cancelled_without_an_answer_in_time_goes_through_when_repeated()
    {
        var shipment = await ConfirmedShipmentAsync();
        Delivery.HoldUp();
        await ShouldBeUnavailableAsync(shipment);
        Delivery.LetGo();
        while (await DeliveryStatusAsync(shipment) != DeliveryStatus.Cancelled)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(50), Cancellation);
        }

        (await ShipmentStatusAsync(shipment)).Should().Be(ShipmentStatus.Confirmed);

        (await CancelAsync(shipment) is Shipment).Should().BeTrue();

        (await ShipmentStatusAsync(shipment)).Should().Be(ShipmentStatus.Cancelled);
        (
            await _system.QueryDeliveryAsync(db =>
                db.PickupSlots.Where(s => s.Id == _slot.Id).Select(s => s.Reserved).SingleAsync()
            )
        )
            .Should()
            .Be(0, "the pickup is given back once");
    }

    [Fact]
    public async Task A_refusal_is_answered_with_its_reason_and_nothing_changes()
    {
        var shipment = await ConfirmedShipmentAsync();
        await _system.QueryDeliveryAsync(db =>
            db.Database.ExecuteSqlAsync(
                $"UPDATE delivery.delivery_jobs SET status = 'PickedUp'",
                Cancellation
            )
        );

        (await CancelAsync(shipment) is RuleViolation).Should().BeTrue();

        (await ShipmentStatusAsync(shipment)).Should().Be(ShipmentStatus.Confirmed);
    }

    private async Task<ShipmentId> ConfirmedShipmentAsync()
    {
        var shipment = await _system.InScopeAsync(async provider =>
            await provider
                .GetRequiredService<BookShipment>()
                .ExecuteAsync(TestData.BookingIn(_slot.Id), Cancellation) switch
            {
                Shipment booked => booked,
                RuleViolation violation => throw new InvalidOperationException(violation.Reason),
            }
        );
        (await ShipmentStatusAsync(shipment.Id)).Should().Be(ShipmentStatus.Confirmed);
        return shipment.Id;
    }

    private async Task ShouldBeUnavailableAsync(ShipmentId shipmentId)
    {
        var waited = Stopwatch.StartNew();

        var act = () => CancelAsync(shipmentId);

        await act.Should().ThrowAsync<ServiceUnavailableException>();
        waited
            .Elapsed.Should()
            .BeGreaterThan(ProviderResilience.TotalTimeout * 0.9)
            .And.BeLessThan(ProviderResilience.TotalTimeout * 1.5);
    }

    private async Task<CommandResult<Shipment>> CancelAsync(ShipmentId shipmentId)
    {
        await using var scope = _system.Services.CreateAsyncScope();
        return await scope
            .ServiceProvider.GetRequiredService<CancelShipment>()
            .ExecuteAsync(shipmentId, Cancellation);
    }

    private Task<ShipmentStatus> ShipmentStatusAsync(ShipmentId id) =>
        _system.QueryAsync(db =>
            db.Shipments.Where(s => s.Id == id).Select(s => s.Status).SingleAsync()
        );

    private Task<DeliveryStatus> DeliveryStatusAsync(ShipmentId id) =>
        _system.QueryDeliveryAsync(db =>
            db.DeliveryJobs.Where(j => j.ShipmentId == id).Select(j => j.Status).SingleAsync()
        );
}
