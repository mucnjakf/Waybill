using Waybill.SharedKernel;

namespace Waybill.Shipments.Contracts;

/// <summary>The delivery address of a shipment was changed before pickup.</summary>
public sealed record ShipmentRedirected(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    DateTimeOffset OccurredAt
) : IIntegrationEvent;
