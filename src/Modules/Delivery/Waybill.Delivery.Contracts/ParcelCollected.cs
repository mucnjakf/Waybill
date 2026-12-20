using Waybill.SharedKernel;

namespace Waybill.Delivery.Contracts;

/// <summary>The recipient collected the parcels of a shipment from a locker: they are delivered.</summary>
public sealed record ParcelCollected(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    LockerId LockerId,
    DateTimeOffset OccurredAt
) : IIntegrationEvent;
