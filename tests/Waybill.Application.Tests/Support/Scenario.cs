using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Waybill.Application.Billing;
using Waybill.Application.Delivery;
using Waybill.Application.Notifications;
using Waybill.Application.Pricing;
using Waybill.Application.Shipments;
using Waybill.Application.Tests.Fakes;
using Waybill.Application.Tracking;
using Waybill.Domain.Common;
using Waybill.Domain.Delivery;
using Waybill.Domain.Shipments;

namespace Waybill.Application.Tests.Support;

/// <summary>The application wired to in-memory fakes; each test starts from an empty system.</summary>
internal sealed class Scenario
{
    public FakeTimeProvider Clock { get; } = new(TestData.Now);

    public InMemoryShipments Shipments { get; } = new();

    public InMemoryPayments Payments { get; } = new();

    public InMemoryDeliveryJobs DeliveryJobs { get; } = new();

    public InMemoryPickupSlots PickupSlots { get; } = new();

    public InMemoryTrackingEvents TrackingEvents { get; } = new();

    public InMemoryNotifications Notifications { get; } = new();

    public FakePaymentProvider PaymentProvider { get; } = new();

    public FakeNotificationProvider NotificationProvider { get; } = new();

    public FakeUnitOfWork UnitOfWork { get; } = new();

    public BookShipment BookShipment() =>
        new(
            new GetQuote(new InMemoryTariffs()),
            PaymentAuthorizer(),
            PickupScheduler(),
            Shipments,
            UnitOfWork,
            Clock
        );

    public CancelShipment CancelShipment() => new(Shipments, PickupScheduler(), UnitOfWork, Clock);

    public ConfirmPickup ConfirmPickup() => new(DeliveryJobs, UnitOfWork, Clock);

    public RecordDeliveryAttempt RecordDeliveryAttempt() => new(DeliveryJobs, UnitOfWork, Clock);

    public CollectParcels CollectParcels() => new(DeliveryJobs, UnitOfWork, Clock);

    public PaymentSettlement PaymentSettlement() =>
        new(
            Payments,
            PaymentProvider,
            PaymentAuthorizer(),
            UnitOfWork,
            Clock,
            NullLogger<PaymentSettlement>.Instance
        );

    public ShipmentProgress ShipmentProgress() => new(Shipments, UnitOfWork);

    public TrackingTimelineUpdater TrackingTimelineUpdater() => new(TrackingEvents, UnitOfWork);

    public NotificationSender NotificationSender() =>
        new(Shipments, Notifications, NotificationProvider, UnitOfWork, Clock);

    public PickupSlot OpenSlot(int capacity = 10, int reserved = 0) =>
        PickupSlots.Add(TestData.SlotIn(TestData.SenderArea, capacity), reserved);

    public static BookShipmentCommand BookingIn(PickupSlot slot, LockerId? lockerId = null) =>
        new()
        {
            Sender = TestData.Sender,
            Recipient = TestData.Recipient,
            Parcels = [TestData.ParcelOf(2m)],
            ServiceLevel = Domain.Common.ServiceLevel.Standard,
            PickupSlotId = slot.Id,
            LockerId = lockerId,
        };

    /// <summary>Books a shipment that is confirmed, then forgets what the booking did.</summary>
    public async Task<Shipment> ConfirmedShipmentAsync(LockerId? lockerId = null)
    {
        var shipment = (
            await BookShipment()
                .ExecuteAsync(BookingIn(OpenSlot(), lockerId), CancellationToken.None)
        ).ShouldSucceed();
        shipment.Status.Should().Be(ShipmentStatus.Confirmed);
        shipment.ClearDomainEvents();
        foreach (var payment in Payments.All)
        {
            payment.ClearDomainEvents();
        }

        foreach (var deliveryJob in DeliveryJobs.All)
        {
            deliveryJob.ClearDomainEvents();
        }

        PaymentProvider.Calls.Clear();
        return shipment;
    }

    private PaymentAuthorizer PaymentAuthorizer() =>
        new(Payments, PaymentProvider, Clock, NullLogger<PaymentAuthorizer>.Instance);

    private PickupScheduler PickupScheduler() => new(PickupSlots, DeliveryJobs, Clock);
}
