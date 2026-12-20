using Waybill.Domain.Common;

namespace Waybill.Domain.Delivery.Events;

public sealed record ParcelPlacedInLocker(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    LockerId LockerId,
    PickupCode PickupCode,
    DateTimeOffset OccurredAt
) : IDomainEvent;
