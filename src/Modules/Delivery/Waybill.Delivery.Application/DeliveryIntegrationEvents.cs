using Waybill.SharedKernel;
using Events = Waybill.Delivery.Domain.Events;

namespace Waybill.Delivery.Application;

/// <summary>
/// What Delivery publishes to the other contexts: the integration event of each domain event that
/// another context consumes. Domain events without one stay inside the module.
/// </summary>
public static class DeliveryIntegrationEvents
{
    public static IIntegrationEvent? From(IDomainEvent domainEvent) =>
        domainEvent switch
        {
            Events.ParcelPickedUp e => new Contracts.ParcelPickedUp(
                e.ShipmentId,
                e.TrackingNumber,
                e.Courier.Value,
                e.OccurredAt
            ),
            Events.DeliveryAttemptFailed e => new Contracts.DeliveryAttemptFailed(
                e.ShipmentId,
                e.TrackingNumber,
                e.AttemptNumber,
                e.Reason,
                e.OccurredAt
            ),
            Events.ParcelDelivered e => new Contracts.ParcelDelivered(
                e.ShipmentId,
                e.TrackingNumber,
                e.ReceivedBy,
                e.OccurredAt
            ),
            Events.ParcelPlacedInLocker e => new Contracts.ParcelPlacedInLocker(
                e.ShipmentId,
                e.TrackingNumber,
                e.LockerId,
                e.PickupCode.Value,
                e.OccurredAt
            ),
            Events.ParcelCollected e => new Contracts.ParcelCollected(
                e.ShipmentId,
                e.TrackingNumber,
                e.LockerId,
                e.OccurredAt
            ),
            _ => null,
        };
}
