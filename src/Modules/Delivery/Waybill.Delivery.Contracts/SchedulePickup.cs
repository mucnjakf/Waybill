using Waybill.SharedKernel;

namespace Waybill.Delivery.Contracts;

/// <summary>
/// Asks Delivery to reserve a pickup in a slot and schedule the delivery of a shipment. The answer
/// is a <see cref="Result{T}"/> of <see cref="PickupScheduled"/>, or the reason the pickup cannot be
/// scheduled, such as a full slot.
/// </summary>
public sealed record SchedulePickup(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    PickupSlotId PickupSlotId
);
