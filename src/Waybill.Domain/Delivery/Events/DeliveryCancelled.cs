using Waybill.Domain.Common;

namespace Waybill.Domain.Delivery.Events;

public sealed record DeliveryCancelled(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    PickupSlotId PickupSlotId,
    DateTimeOffset OccurredAt
) : IDomainEvent;
