using Waybill.SharedKernel;

namespace Waybill.Shipments.Contracts;

/// <summary>
/// A shipment was booked: its payment is authorised and its pickup is scheduled. It carries the
/// parties' contact details, so that no context has to ask Shipments for them later.
/// </summary>
public sealed record ShipmentConfirmed(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    ContactDetails Contacts,
    DateTimeOffset OccurredAt
) : IIntegrationEvent;
