using Waybill.SharedKernel;

namespace Waybill.Shipments.Contracts;

/// <summary>A shipment was cancelled before pickup.</summary>
public sealed record ShipmentCancelled(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    DateTimeOffset OccurredAt
) : IIntegrationEvent;
