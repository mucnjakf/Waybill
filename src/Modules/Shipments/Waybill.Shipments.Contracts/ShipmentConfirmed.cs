using Waybill.SharedKernel;

namespace Waybill.Shipments.Contracts;

/// <summary>A shipment was booked: its payment is authorised and its pickup is scheduled.</summary>
public sealed record ShipmentConfirmed(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    DateTimeOffset OccurredAt
) : IIntegrationEvent;
