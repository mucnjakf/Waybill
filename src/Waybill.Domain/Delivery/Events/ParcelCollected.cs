using Waybill.Domain.Common;

namespace Waybill.Domain.Delivery.Events;

public sealed record ParcelCollected(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    LockerId LockerId,
    DateTimeOffset OccurredAt
) : IDomainEvent;
