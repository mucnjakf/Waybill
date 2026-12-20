using Waybill.SharedKernel;
using Events = Waybill.Shipments.Domain.Events;

namespace Waybill.Shipments.Application;

/// <summary>
/// What Shipments publishes to the other contexts: the integration event of each domain event that
/// another context consumes. Domain events without one stay inside the module.
/// </summary>
public static class ShipmentsIntegrationEvents
{
    public static IIntegrationEvent? From(IDomainEvent domainEvent) =>
        domainEvent switch
        {
            Events.ShipmentConfirmed e => new Contracts.ShipmentConfirmed(
                e.ShipmentId,
                e.TrackingNumber,
                new Contracts.ContactDetails(e.Sender.Email, e.Recipient.Email, e.Recipient.Phone),
                e.OccurredAt
            ),
            Events.ShipmentRedirected e => new Contracts.ShipmentRedirected(
                e.ShipmentId,
                e.TrackingNumber,
                e.OccurredAt
            ),
            Events.ShipmentCancelled e => new Contracts.ShipmentCancelled(
                e.ShipmentId,
                e.TrackingNumber,
                e.OccurredAt
            ),
            _ => null,
        };
}
