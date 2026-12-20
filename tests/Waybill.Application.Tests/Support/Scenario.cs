using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Waybill.Application.Tests.Fakes;
using Waybill.Billing.Application;
using Waybill.Billing.Contracts;
using Waybill.Delivery.Application;
using Waybill.Delivery.Contracts;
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

    public FakeBookingProcess BookingProcess { get; } = new();

    public FakeShipmentsUnitOfWork ShipmentsUnitOfWork { get; } = new();

    public FakeDeliveryUnitOfWork DeliveryUnitOfWork { get; } = new();

    public FakeBillingUnitOfWork BillingUnitOfWork { get; } = new();

    public FakeNotificationsUnitOfWork NotificationsUnitOfWork { get; } = new();

    public BookShipment BookShipment() =>
        new(
            new InProcessPricing(),
            Delivery(),
            Shipments,
            BookingProcess,
            ShipmentsUnitOfWork,
            Clock
        );

    public BookingOutcomeHandler BookingOutcomeHandler() =>
        new(Shipments, ShipmentsUnitOfWork, Clock);

    public AuthorizePaymentHandler AuthorizePaymentHandler() =>
        new(Payments, PaymentAuthorizer(), BillingUnitOfWork);

    public VoidPaymentHandler VoidPaymentHandler() =>
        new(Payments, PaymentAuthorizer(), BillingUnitOfWork);

    public SchedulePickupHandler SchedulePickupHandler() =>
        new(PickupSlots, DeliveryJobs, PickupScheduler(), DeliveryUnitOfWork);

    public RedirectShipment RedirectShipment() =>
        new(Shipments, Delivery(), ShipmentsUnitOfWork, Clock);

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

    /// <summary>
    /// Books a shipment and takes the steps of a successful booking, then forgets what they did.
    /// </summary>
    public async Task<Shipment> ConfirmedShipmentAsync()
    {
        var slot = OpenSlot();
        var shipment = (
            await BookShipment().ExecuteAsync(BookingIn(slot), CancellationToken.None)
        ).ShouldSucceed();
        await AuthorizePaymentHandler()
            .HandleAsync(new AuthorizePayment(shipment.Id, shipment.Price), CancellationToken.None);
        await SchedulePickupHandler()
            .HandleAsync(
                new SchedulePickup(
                    shipment.Id,
                    shipment.TrackingNumber,
                    slot.Id,
                    shipment.Recipient.Address.PostalCode
                ),
                CancellationToken.None
            );
        await BookingOutcomeHandler()
            .HandleAsync(new ConfirmShipment(shipment.Id), CancellationToken.None);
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

    private InProcessDelivery Delivery()
    {
        var pickupScheduler = PickupScheduler();
        return new(
            new FindPickupSlotHandler(pickupScheduler),
            new RedirectDeliveryHandler(DeliveryJobs, DeliveryUnitOfWork),
            new CancelPickupHandler(pickupScheduler, DeliveryUnitOfWork)
        );
    }

    private PaymentAuthorizer PaymentAuthorizer() =>
        new(Payments, PaymentProvider, Clock, NullLogger<PaymentAuthorizer>.Instance);

    private PickupScheduler PickupScheduler() => new(PickupSlots, DeliveryJobs, Clock);
}
