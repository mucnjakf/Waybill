using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Waybill.Application.Tests.Fakes;
using Waybill.Billing.Application;
using Waybill.Delivery.Application;
using Waybill.Delivery.Domain;
using Waybill.Notifications.Application;
using Waybill.Shipments.Application;
using Waybill.Shipments.Domain;
using Waybill.Tracking.Application;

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

    public InMemoryShipmentContacts ShipmentContacts { get; } = new();

    public FakePaymentProvider PaymentProvider { get; } = new();

    public FakeNotificationProvider NotificationProvider { get; } = new();

    public FakeShipmentsUnitOfWork ShipmentsUnitOfWork { get; } = new();

    public FakeDeliveryUnitOfWork DeliveryUnitOfWork { get; } = new();

    public FakeBillingUnitOfWork BillingUnitOfWork { get; } = new();

    public FakeNotificationsUnitOfWork NotificationsUnitOfWork { get; } = new();

    public BookShipment BookShipment() =>
        new(new InProcessPricing(), Billing(), Delivery(), Shipments, ShipmentsUnitOfWork, Clock);

    public CancelShipment CancelShipment() =>
        new(Shipments, Delivery(), ShipmentsUnitOfWork, Clock);

    public ConfirmPickup ConfirmPickup() => new(DeliveryJobs, DeliveryUnitOfWork, Clock);

    public RecordDeliveryAttempt RecordDeliveryAttempt() =>
        new(DeliveryJobs, DeliveryUnitOfWork, Clock);

    public PaymentSettlement PaymentSettlement() =>
        new(
            Payments,
            PaymentProvider,
            PaymentAuthorizer(),
            BillingUnitOfWork,
            Clock,
            NullLogger<PaymentSettlement>.Instance
        );

    public ShipmentProgress ShipmentProgress() => new(Shipments, ShipmentsUnitOfWork);

    public TrackingTimelineUpdater TrackingTimelineUpdater() => new(TrackingEvents);

    public NotificationSender NotificationSender() =>
        new(ShipmentContacts, Notifications, NotificationProvider, NotificationsUnitOfWork, Clock);

    public PickupSlot OpenSlot(int capacity = 10, int reserved = 0) =>
        PickupSlots.Add(TestData.SlotIn(TestData.SenderArea, capacity), reserved);

    public static BookShipmentCommand BookingIn(PickupSlot slot) =>
        new()
        {
            Sender = TestData.Sender,
            Recipient = TestData.Recipient,
            Parcels = [TestData.ParcelOf(2m)],
            ServiceLevel = SharedKernel.ServiceLevel.Standard,
            PickupSlotId = slot.Id,
        };

    /// <summary>Books a shipment that is confirmed, then forgets what the booking did.</summary>
    public async Task<Shipment> ConfirmedShipmentAsync()
    {
        var shipment = (
            await BookShipment().ExecuteAsync(BookingIn(OpenSlot()), CancellationToken.None)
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
        ShipmentsUnitOfWork.Forget();
        BillingUnitOfWork.Forget();
        DeliveryUnitOfWork.Forget();
        return shipment;
    }

    private InProcessBilling Billing() =>
        new(
            new AuthorizePaymentHandler(PaymentAuthorizer(), BillingUnitOfWork),
            new VoidPaymentHandler(Payments, PaymentAuthorizer(), BillingUnitOfWork)
        );

    private InProcessDelivery Delivery()
    {
        var pickupScheduler = PickupScheduler();
        return new(
            new FindPickupSlotHandler(pickupScheduler),
            new SchedulePickupHandler(PickupSlots, pickupScheduler, DeliveryUnitOfWork),
            new CancelPickupHandler(pickupScheduler, DeliveryUnitOfWork)
        );
    }

    private PaymentAuthorizer PaymentAuthorizer() =>
        new(Payments, PaymentProvider, Clock, NullLogger<PaymentAuthorizer>.Instance);

    private PickupScheduler PickupScheduler() => new(PickupSlots, DeliveryJobs, Clock);
}
