using Waybill.SharedKernel;

namespace Waybill.Delivery.Contracts;

/// <summary>
/// The parcels of a shipment wait in a locker, where the recipient collects them with the pickup
/// code. Only the recipient may learn the code.
/// </summary>
public sealed record ParcelPlacedInLocker(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    LockerId LockerId,
    string PickupCode,
    DateTimeOffset OccurredAt
) : IIntegrationEvent;
