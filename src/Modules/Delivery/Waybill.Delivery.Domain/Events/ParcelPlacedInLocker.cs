using Waybill.SharedKernel;

namespace Waybill.Delivery.Domain.Events;

public sealed record ParcelPlacedInLocker(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    LockerId LockerId,
    PickupCode PickupCode,
    DateTimeOffset OccurredAt
) : IDomainEvent;
