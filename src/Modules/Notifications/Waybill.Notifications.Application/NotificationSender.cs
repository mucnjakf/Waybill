using Waybill.BuildingBlocks.Application;
using Waybill.BuildingBlocks.Application.Providers;
using Waybill.Delivery.Contracts;
using Waybill.Notifications.Domain;
using Waybill.SharedKernel;
using Waybill.Shipments.Contracts;

namespace Waybill.Notifications.Application;

/// <summary>
/// Sends one message per shipment milestone and records whether the provider accepted it. A provider
/// failure is recorded as a failed notification; it is not retried.
/// </summary>
/// <remarks>
/// The contact details arrive with the shipment's confirmation and are kept here; the later
/// milestones carry only the shipment, so Notifications never asks Shipments for them.
/// <para>
/// A recorded notification is never sent again. If the process dies after the provider accepted a
/// message and before it is recorded, the event is delivered again and the message is sent twice: the
/// provider offers no way to recognise it.
/// </para>
/// </remarks>
public sealed class NotificationSender(
    IShipmentContactsRepository shipmentContacts,
    INotificationRepository notifications,
    INotificationProvider notificationProvider,
    INotificationsUnitOfWork unitOfWork,
    TimeProvider timeProvider
)
    : IIntegrationEventHandler<ShipmentConfirmed>,
        IIntegrationEventHandler<ShipmentCancelled>,
        IIntegrationEventHandler<ParcelPickedUp>,
        IIntegrationEventHandler<DeliveryAttemptFailed>,
        IIntegrationEventHandler<ParcelDelivered>,
        IIntegrationEventHandler<ParcelPlacedInLocker>,
        IIntegrationEventHandler<ParcelCollected>
{
    public async Task HandleAsync(
        ShipmentConfirmed integrationEvent,
        CancellationToken cancellationToken
    )
    {
        var contacts = await shipmentContacts.FindAsync(
            integrationEvent.ShipmentId,
            cancellationToken
        ) ?? Keep(integrationEvent);
        await SendAsync(
            contacts,
            integrationEvent.TrackingNumber,
            NotificationTemplate.BookingConfirmed,
            cancellationToken
        );
    }

    public async Task HandleAsync(
        ShipmentCancelled integrationEvent,
        CancellationToken cancellationToken
    ) =>
        await SendAsync(
            await ContactsOfAsync(integrationEvent.ShipmentId, cancellationToken),
            integrationEvent.TrackingNumber,
            NotificationTemplate.BookingCancelled,
            cancellationToken
        );

    public async Task HandleAsync(
        ParcelPickedUp integrationEvent,
        CancellationToken cancellationToken
    ) =>
        await SendAsync(
            await ContactsOfAsync(integrationEvent.ShipmentId, cancellationToken),
            integrationEvent.TrackingNumber,
            NotificationTemplate.ParcelPickedUp,
            cancellationToken
        );

    public async Task HandleAsync(
        DeliveryAttemptFailed integrationEvent,
        CancellationToken cancellationToken
    ) =>
        await SendAsync(
            await ContactsOfAsync(integrationEvent.ShipmentId, cancellationToken),
            integrationEvent.TrackingNumber,
            NotificationTemplate.DeliveryAttemptFailed,
            cancellationToken
        );

    public async Task HandleAsync(
        ParcelDelivered integrationEvent,
        CancellationToken cancellationToken
    ) =>
        await SendAsync(
            await ContactsOfAsync(integrationEvent.ShipmentId, cancellationToken),
            integrationEvent.TrackingNumber,
            NotificationTemplate.ParcelDelivered,
            cancellationToken
        );

    public async Task HandleAsync(
        ParcelPlacedInLocker integrationEvent,
        CancellationToken cancellationToken
    ) =>
        await SendAsync(
            await ContactsOfAsync(integrationEvent.ShipmentId, cancellationToken),
            integrationEvent.TrackingNumber,
            NotificationTemplate.ParcelInLocker,
            cancellationToken,
            integrationEvent.PickupCode
        );

    public async Task HandleAsync(
        ParcelCollected integrationEvent,
        CancellationToken cancellationToken
    ) =>
        await SendAsync(
            await ContactsOfAsync(integrationEvent.ShipmentId, cancellationToken),
            integrationEvent.TrackingNumber,
            NotificationTemplate.ParcelDelivered,
            cancellationToken
        );

    private ShipmentContacts Keep(ShipmentConfirmed confirmed)
    {
        var contacts = ShipmentContacts.Record(
            confirmed.ShipmentId,
            confirmed.Contacts.SenderEmail,
            confirmed.Contacts.RecipientEmail,
            confirmed.Contacts.RecipientPhone
        );
        shipmentContacts.Add(contacts);
        return contacts;
    }

    /// <summary>
    /// Every milestone after the confirmation finds the contacts kept from it. If there are none, the
    /// confirmation is still on its way: it comes from Shipments, most of the milestones from Delivery.
    /// </summary>
    private async Task<ShipmentContacts> ContactsOfAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    ) =>
        await shipmentContacts.FindAsync(shipmentId, cancellationToken)
        ?? throw new EarlyEventException(
            $"The confirmation of shipment {shipmentId} has not been received yet."
        );

    private async Task SendAsync(
        ShipmentContacts contacts,
        TrackingNumber trackingNumber,
        NotificationTemplate template,
        CancellationToken cancellationToken,
        string? pickupCode = null
    )
    {
        var message = MessageFor(contacts, trackingNumber, template) with
        {
            PickupCode = pickupCode,
        };
        var delivery = await notificationProvider.SendAsync(message, cancellationToken);
        var now = timeProvider.GetUtcNow();
        notifications.Add(
            delivery switch
            {
                MessageAccepted accepted => Notification.Sent(
                    contacts.ShipmentId,
                    message.Channel,
                    message.Recipient,
                    template,
                    accepted.ProviderMessageId,
                    now,
                    pickupCode
                ),
                ProviderFailure failure => Notification.Failed(
                    contacts.ShipmentId,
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
        ShipmentContacts contacts,
        TrackingNumber trackingNumber,
        NotificationTemplate template
    ) =>
        template switch
        {
            NotificationTemplate.BookingConfirmed
            or NotificationTemplate.BookingCancelled
            or NotificationTemplate.ParcelDelivered => new NotificationMessage(
                NotificationChannel.Email,
                contacts.SenderEmail,
                template,
                trackingNumber
            ),
            NotificationTemplate.ParcelPickedUp => new NotificationMessage(
                NotificationChannel.Email,
                contacts.RecipientEmail,
                template,
                trackingNumber
            ),
            NotificationTemplate.DeliveryAttemptFailed or NotificationTemplate.ParcelInLocker =>
                new NotificationMessage(
                    NotificationChannel.Sms,
                    contacts.RecipientPhone,
                    template,
                    trackingNumber
                ),
        };
}
