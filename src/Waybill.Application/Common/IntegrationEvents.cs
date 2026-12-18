using Waybill.SharedKernel;
using DeliveryContracts = Waybill.Delivery.Contracts;
using DeliveryEvents = Waybill.Domain.Delivery.Events;
using ShipmentsContracts = Waybill.Shipments.Contracts;
using ShipmentsEvents = Waybill.Domain.Shipments.Events;

namespace Waybill.Application.Common;

/// <summary>
/// What the contexts not yet extracted publish to the modules: the integration event of each domain
/// event that another context consumes. Domain events without one stay inside their context.
/// </summary>
public static class IntegrationEvents
{
    public static IIntegrationEvent? From(IDomainEvent domainEvent) =>
        domainEvent switch
        {
            ShipmentsEvents.ShipmentConfirmed e => new ShipmentsContracts.ShipmentConfirmed(
                e.ShipmentId,
                e.TrackingNumber,
                new ShipmentsContracts.ContactDetails(
                    e.Sender.Email,
                    e.Recipient.Email,
                    e.Recipient.Phone
                ),
                e.OccurredAt
            ),
            ShipmentsEvents.ShipmentCancelled e => new ShipmentsContracts.ShipmentCancelled(
                e.ShipmentId,
                e.TrackingNumber,
                e.OccurredAt
            ),
            DeliveryEvents.ParcelPickedUp e => new DeliveryContracts.ParcelPickedUp(
                e.ShipmentId,
                e.TrackingNumber,
                e.Courier.Value,
                e.OccurredAt
            ),
            DeliveryEvents.DeliveryAttemptFailed e => new DeliveryContracts.DeliveryAttemptFailed(
                e.ShipmentId,
                e.TrackingNumber,
                e.AttemptNumber,
                e.Reason,
                e.OccurredAt
            ),
            DeliveryEvents.ParcelDelivered e => new DeliveryContracts.ParcelDelivered(
                e.ShipmentId,
                e.TrackingNumber,
                e.ReceivedBy,
                e.OccurredAt
            ),
            _ => null,
        };
}
