using Waybill.Delivery.Contracts;
using Waybill.Domain.Common;
using Waybill.Shipments.Contracts;
using DeliveryEvents = Waybill.Domain.Delivery.Events;
using ShipmentEvents = Waybill.Domain.Shipments.Events;

namespace Waybill.Application.Common.Events;

/// <summary>
/// What the monolith publishes to the Notifications service: the integration event of each domain
/// event the service reports. The other domain events stay inside the monolith.
/// </summary>
public static class IntegrationEvents
{
    public static IIntegrationEvent? From(IDomainEvent domainEvent) =>
        domainEvent switch
        {
            ShipmentEvents.ShipmentConfirmed e => new ShipmentConfirmed(
                e.ShipmentId.Value,
                e.TrackingNumber.Value,
                new ContactDetails(e.Sender.Email, e.Recipient.Email, e.Recipient.Phone),
                e.OccurredAt
            ),
            ShipmentEvents.ShipmentCancelled e => new ShipmentCancelled(
                e.ShipmentId.Value,
                e.TrackingNumber.Value,
                e.OccurredAt
            ),
            DeliveryEvents.ParcelPickedUp e => new ParcelPickedUp(
                e.ShipmentId.Value,
                e.TrackingNumber.Value,
                e.Courier.Value,
                e.OccurredAt
            ),
            DeliveryEvents.DeliveryAttemptFailed e => new DeliveryAttemptFailed(
                e.ShipmentId.Value,
                e.TrackingNumber.Value,
                e.AttemptNumber,
                e.Reason,
                e.OccurredAt
            ),
            DeliveryEvents.ParcelDelivered e => new ParcelDelivered(
                e.ShipmentId.Value,
                e.TrackingNumber.Value,
                e.ReceivedBy,
                e.OccurredAt
            ),
            _ => null,
        };
}
