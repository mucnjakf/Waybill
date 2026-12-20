using Waybill.SharedKernel;

namespace Waybill.Delivery.Contracts;

/// <summary>
/// Asks Delivery to reserve a pickup in a slot and schedule the delivery of a shipment. Delivery
/// answers with an <see cref="IPickupDecision"/>. Asking again for a scheduled shipment reserves
/// nothing more.
/// </summary>
/// <param name="ShipmentId">The shipment.</param>
/// <param name="TrackingNumber">Its public reference.</param>
/// <param name="PickupSlotId">The slot in which the parcels are picked up.</param>
/// <param name="LockerId">The locker to deliver to; none for a delivery to the door.</param>
public sealed record SchedulePickup(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    PickupSlotId PickupSlotId,
    LockerId? LockerId = null
);
