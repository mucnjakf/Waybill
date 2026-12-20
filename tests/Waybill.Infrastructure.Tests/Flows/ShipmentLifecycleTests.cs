using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Waybill.Billing.Application;
using Waybill.Billing.Domain;
using Waybill.Delivery.Application;
using Waybill.Delivery.Contracts;
using Waybill.Delivery.Domain;
using Waybill.Infrastructure.Tests.Persistence;
using Waybill.Infrastructure.Tests.Support;
using Waybill.Notifications.Application;
using Waybill.Notifications.Domain;
using Waybill.SharedKernel;
using Waybill.Shipments.Application;
using Waybill.Shipments.Domain;
using Waybill.Tracking.Domain;

namespace Waybill.Infrastructure.Tests.Flows;

/// <summary>
/// The use cases running on the real database with the real event dispatch; only the external
/// providers are faked. Shows that what the request commits and what the handlers add afterwards
/// end up in the database together.
/// </summary>
public sealed class ShipmentLifecycleTests(PostgresFixture postgres)
{
    [Fact]
    public async Task A_booking_is_confirmed_with_its_payment_delivery_job_timeline_and_notification()
    {
        await using var system = await StartAsync();
        var slot = await RoundTripTests.FirstSenderSlotAsync(system);

        var shipment = await BookAsync(system, slot.Id);

        shipment.Status.Should().Be(ShipmentStatus.Confirmed);
        shipment.ConfirmedAt.Should().NotBeNull();
        (await system.QueryAsync(db => db.BookingSagas.CountAsync()))
            .Should()
            .Be(0, "a saga that has ended is deleted");
        (await system.QueryBillingAsync(db => db.Payments.SingleAsync()))
            .Status.Should()
            .Be(PaymentStatus.Authorized);
        (await system.QueryDeliveryAsync(db => db.DeliveryJobs.SingleAsync()))
            .PickupSlotId.Should()
            .Be(slot.Id);
        (await ReservedAsync(system, slot.Id)).Should().Be(1);
        (await TimelineAsync(system)).Should().Equal(TrackingEventType.Booked);
        (await system.QueryNotificationsAsync(db => db.Notifications.SingleAsync()))
            .Template.Should()
            .Be(NotificationTemplate.BookingConfirmed);
    }

    [Fact]
    public async Task A_booking_for_a_full_slot_is_rejected_and_its_authorisation_voided()
    {
        await using var system = await StartAsync(slotCapacity: 1);
        var slot = await RoundTripTests.FirstSenderSlotAsync(system);
        await BookAsync(system, slot.Id);

        var second = await BookAsync(system, slot.Id);

        second.Status.Should().Be(ShipmentStatus.Rejected);
        second.RejectionReason.Should().Be(PickupScheduler.SlotFullReason);
        (
            await system.QueryBillingAsync(db =>
                db.Payments.SingleAsync(p => p.ShipmentId == second.Id)
            )
        )
            .Status.Should()
            .Be(PaymentStatus.Voided);
        (await system.QueryDeliveryAsync(db => db.DeliveryJobs.CountAsync())).Should().Be(1);
        (await ReservedAsync(system, slot.Id)).Should().Be(1);
    }

    [Fact]
    public async Task Pickup_and_delivery_move_the_shipment_capture_the_payment_and_fill_the_timeline()
    {
        await using var system = await StartAsync();
        var slot = await RoundTripTests.FirstSenderSlotAsync(system);
        var shipment = await BookAsync(system, slot.Id);

        await system.InScopeAsync(provider =>
            provider
                .GetRequiredService<ConfirmPickup>()
                .ExecuteAsync(
                    new ConfirmPickupCommand(shipment.Id, CourierId.For(slot.Area, 1)),
                    CancellationToken.None
                )
        );
        await system.InScopeAsync(provider =>
            provider
                .GetRequiredService<RecordDeliveryAttempt>()
                .ExecuteAsync(
                    new RecordDeliveryAttemptCommand(
                        shipment.Id,
                        new FailedAttempt("Nobody at home")
                    ),
                    CancellationToken.None
                )
        );
        await system.InScopeAsync(provider =>
            provider
                .GetRequiredService<RecordDeliveryAttempt>()
                .ExecuteAsync(
                    new RecordDeliveryAttemptCommand(
                        shipment.Id,
                        new SuccessfulAttempt("Ivo Ivić")
                    ),
                    CancellationToken.None
                )
        );

        var stored = await system.QueryAsync(db => db.Shipments.SingleAsync());
        stored.Status.Should().Be(ShipmentStatus.Delivered);
        stored.PickedUpAt.Should().NotBeNull();
        (await system.QueryBillingAsync(db => db.Payments.SingleAsync()))
            .Status.Should()
            .Be(PaymentStatus.Captured);
        (await TimelineAsync(system))
            .Should()
            .Equal(
                TrackingEventType.Booked,
                TrackingEventType.PickedUp,
                TrackingEventType.DeliveryAttemptFailed,
                TrackingEventType.Delivered
            );
        (await system.QueryNotificationsAsync(db => db.Notifications.CountAsync())).Should().Be(4);
    }

    [Fact]
    public async Task Redirecting_saves_the_address_and_the_delivery_area_and_records_the_redirect()
    {
        await using var system = await StartAsync();
        var slot = await RoundTripTests.FirstSenderSlotAsync(system);
        var shipment = await BookAsync(system, slot.Id);
        var address = TestData.Recipient.Address with { PostalCode = PostalCode.From("31000") };

        var result = await system.InScopeAsync(provider =>
            provider
                .GetRequiredService<RedirectShipment>()
                .ExecuteAsync(shipment.Id, address, CancellationToken.None)
        );

        (result is Shipment).Should().BeTrue();
        (await system.QueryAsync(db => db.Shipments.SingleAsync()))
            .Recipient.Should()
            .Be(TestData.Recipient with { Address = address });
        (await system.QueryDeliveryAsync(db => db.DeliveryJobs.SingleAsync()))
            .DeliveryArea.Should()
            .Be(DeliveryArea.For(address.PostalCode));
        (await TimelineAsync(system))
            .Should()
            .Equal(TrackingEventType.Booked, TrackingEventType.Redirected);
    }

    [Fact]
    public async Task A_redirect_delivery_refuses_changes_nothing()
    {
        await using var system = await StartAsync();
        var slot = await RoundTripTests.FirstSenderSlotAsync(system);
        var shipment = await BookAsync(system, slot.Id);
        await system.QueryDeliveryAsync(db =>
            db.Database.ExecuteSqlAsync($"UPDATE delivery.delivery_jobs SET status = 'PickedUp'")
        );

        var result = await system.InScopeAsync(provider =>
            provider
                .GetRequiredService<RedirectShipment>()
                .ExecuteAsync(
                    shipment.Id,
                    TestData.Recipient.Address with
                    {
                        PostalCode = PostalCode.From("31000"),
                    },
                    CancellationToken.None
                )
        );

        (result is RuleViolation).Should().BeTrue();
        (await system.QueryAsync(db => db.Shipments.SingleAsync()))
            .Recipient.Should()
            .Be(TestData.Recipient);
    }

    [Fact]
    public async Task Cancelling_releases_the_slot_voids_the_payment_and_records_the_cancellation()
    {
        await using var system = await StartAsync();
        var slot = await RoundTripTests.FirstSenderSlotAsync(system);
        var shipment = await BookAsync(system, slot.Id);

        var result = await system.InScopeAsync(provider =>
            provider
                .GetRequiredService<CancelShipment>()
                .ExecuteAsync(shipment.Id, CancellationToken.None)
        );

        (result is Shipment).Should().BeTrue();
        (await system.QueryAsync(db => db.Shipments.SingleAsync()))
            .Status.Should()
            .Be(ShipmentStatus.Cancelled);
        (await system.QueryDeliveryAsync(db => db.DeliveryJobs.SingleAsync()))
            .Status.Should()
            .Be(DeliveryStatus.Cancelled);
        (await system.QueryBillingAsync(db => db.Payments.SingleAsync()))
            .Status.Should()
            .Be(PaymentStatus.Voided);
        (await ReservedAsync(system, slot.Id)).Should().Be(0);
        (await TimelineAsync(system))
            .Should()
            .Equal(TrackingEventType.Booked, TrackingEventType.Cancelled);
    }

    private Task<TestSystem> StartAsync(int slotCapacity = 10) =>
        TestSystem.StartAsync(
            postgres,
            services =>
            {
                services.Replace(ServiceDescriptor.Scoped<IPaymentProvider, FakePaymentProvider>());
                services.Replace(
                    ServiceDescriptor.Scoped<INotificationProvider, FakeNotificationProvider>()
                );
            },
            slotCapacity
        );

    /// <summary>Books a shipment, waits for its saga to end and returns the shipment as stored.</summary>
    private static async Task<Shipment> BookAsync(TestSystem system, PickupSlotId slotId)
    {
        var accepted = await system.InScopeAsync(provider => AcceptAsync(provider, slotId));
        accepted.Status.Should().Be(ShipmentStatus.Pending);
        return await system.QueryAsync(db => db.Shipments.SingleAsync(s => s.Id == accepted.Id));
    }

    private static async Task<Shipment> AcceptAsync(
        IServiceProvider provider,
        PickupSlotId slotId
    ) =>
        await provider
            .GetRequiredService<BookShipment>()
            .ExecuteAsync(TestData.BookingIn(slotId), CancellationToken.None) switch
        {
            Shipment shipment => shipment,
            RuleViolation violation => throw new InvalidOperationException(violation.Reason),
        };

    private static Task<List<TrackingEventType>> TimelineAsync(TestSystem system) =>
        system.QueryTrackingAsync(db =>
            db.TrackingEvents.OrderBy(e => e.OccurredAt)
                .ThenBy(e => e.Id)
                .Select(e => e.Type)
                .ToListAsync()
        );

    private static Task<int> ReservedAsync(TestSystem system, PickupSlotId slotId) =>
        system.QueryDeliveryAsync(db =>
            db.PickupSlots.Where(s => s.Id == slotId).Select(s => s.Reserved).SingleAsync()
        );
}
