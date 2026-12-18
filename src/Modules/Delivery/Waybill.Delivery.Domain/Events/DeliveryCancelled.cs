using Waybill.Delivery.Contracts;
using Waybill.SharedKernel;

namespace Waybill.Delivery.Domain.Events;

public sealed record DeliveryCancelled(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    PickupSlotId PickupSlotId,
    DateTimeOffset OccurredAt
) : IDomainEvent;
