using Waybill.SharedKernel;

namespace Waybill.Delivery.Domain.Events;

public sealed record ParcelCollected(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    LockerId LockerId,
    DateTimeOffset OccurredAt
) : IDomainEvent;
