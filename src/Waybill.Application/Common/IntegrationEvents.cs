using Waybill.SharedKernel;
using ShipmentsContracts = Waybill.Shipments.Contracts;
using ShipmentsEvents = Waybill.Domain.Shipments.Events;

namespace Waybill.Application.Common;

/// <summary>
/// What Shipments, not yet extracted, publishes to the modules: the integration event of each domain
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
            _ => null,
        };
}
