using Waybill.Application.Common;
using Waybill.Application.Common.Events;
using Waybill.Application.Common.Providers;
using Waybill.Application.Shipments;
using Waybill.Domain.Common;
using Waybill.Domain.Delivery.Events;
using Waybill.Domain.Notifications;
using Waybill.Domain.Shipments;
using Waybill.Domain.Shipments.Events;

namespace Waybill.Application.Notifications;

/// <summary>
/// Sends one message per shipment milestone and records whether the provider accepted it. A provider
/// failure is recorded as a failed notification; it is not retried.
/// </summary>
/// <remarks>
/// The contact details are read from the shipment itself. This is a deliberate monolith shortcut:
/// once the contexts are separated, they travel with the events instead.
/// </remarks>
public sealed class NotificationSender(
    IShipmentRepository shipments,
    INotificationRepository notifications,
    INotificationProvider notificationProvider,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider
)
    : IDomainEventHandler<ShipmentConfirmed>,
        IDomainEventHandler<ShipmentCancelled>,
        IDomainEventHandler<ParcelPickedUp>,
        IDomainEventHandler<DeliveryAttemptFailed>,
        IDomainEventHandler<ParcelDelivered>,
        IDomainEventHandler<ParcelPlacedInLocker>,
        IDomainEventHandler<ParcelCollected>
{
    public Task HandleAsync(ShipmentConfirmed domainEvent, CancellationToken cancellationToken) =>
        SendAsync(domainEvent.ShipmentId, NotificationTemplate.BookingConfirmed, cancellationToken);

    public Task HandleAsync(ShipmentCancelled domainEvent, CancellationToken cancellationToken) =>
        SendAsync(domainEvent.ShipmentId, NotificationTemplate.BookingCancelled, cancellationToken);

    public Task HandleAsync(ParcelPickedUp domainEvent, CancellationToken cancellationToken) =>
        SendAsync(domainEvent.ShipmentId, NotificationTemplate.ParcelPickedUp, cancellationToken);

    public Task HandleAsync(
        DeliveryAttemptFailed domainEvent,
        CancellationToken cancellationToken
    ) =>
        SendAsync(
            domainEvent.ShipmentId,
            NotificationTemplate.DeliveryAttemptFailed,
            cancellationToken
        );

    public Task HandleAsync(ParcelDelivered domainEvent, CancellationToken cancellationToken) =>
        SendAsync(domainEvent.ShipmentId, NotificationTemplate.ParcelDelivered, cancellationToken);

    public Task HandleAsync(
        ParcelPlacedInLocker domainEvent,
        CancellationToken cancellationToken
    ) =>
        SendAsync(
            domainEvent.ShipmentId,
            NotificationTemplate.ParcelInLocker,
            cancellationToken,
            domainEvent.PickupCode.Value
        );

    public Task HandleAsync(ParcelCollected domainEvent, CancellationToken cancellationToken) =>
        SendAsync(domainEvent.ShipmentId, NotificationTemplate.ParcelDelivered, cancellationToken);

    private async Task SendAsync(
        ShipmentId shipmentId,
        NotificationTemplate template,
        CancellationToken cancellationToken,
        string? pickupCode = null
    )
    {
        var shipment = await shipments.FindAsync(shipmentId, cancellationToken)
            ?? throw new InvalidOperationException(
                $"Notification for shipment {shipmentId}, which does not exist."
            );
        var message = MessageFor(shipment, template) with { PickupCode = pickupCode };
        var delivery = await notificationProvider.SendAsync(message, cancellationToken);
        var now = timeProvider.GetUtcNow();
        notifications.Add(
            delivery switch
            {
                MessageAccepted accepted => Notification.Sent(
                    shipmentId,
                    message.Channel,
                    message.Recipient,
                    template,
                    accepted.ProviderMessageId,
                    now,
                    pickupCode
                ),
                ProviderFailure failure => Notification.Failed(
                    shipmentId,
                    message.Channel,
                    message.Recipient,
                    template,
                    failure.Error,
                    now,
                    pickupCode
                ),
            }
        );
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Who is told about each milestone, and how: the sender about the booking, its cancellation and
    /// the delivery; the recipient about the pickup by e-mail, and about a missed delivery and parcels
    /// in a locker by SMS.
    /// </summary>
    private static NotificationMessage MessageFor(
        Shipment shipment,
        NotificationTemplate template
    ) =>
        template switch
        {
            NotificationTemplate.BookingConfirmed
            or NotificationTemplate.BookingCancelled
            or NotificationTemplate.ParcelDelivered => new NotificationMessage(
                NotificationChannel.Email,
                shipment.Sender.Email,
                template,
                shipment.TrackingNumber
            ),
            NotificationTemplate.ParcelPickedUp => new NotificationMessage(
                NotificationChannel.Email,
                shipment.Recipient.Email,
                template,
                shipment.TrackingNumber
            ),
            NotificationTemplate.DeliveryAttemptFailed or NotificationTemplate.ParcelInLocker =>
                new NotificationMessage(
                    NotificationChannel.Sms,
                    shipment.Recipient.Phone,
                    template,
                    shipment.TrackingNumber
                ),
        };
}
