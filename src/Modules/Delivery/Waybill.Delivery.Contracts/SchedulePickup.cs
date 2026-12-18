using Waybill.SharedKernel;

namespace Waybill.Delivery.Contracts;

/// <summary>
/// Asks Delivery to reserve a pickup in a slot and schedule the delivery of a shipment. Delivery
/// answers with an <see cref="IPickupDecision"/>. Asking again for a scheduled shipment reserves
/// nothing more.
/// </summary>
public sealed record SchedulePickup(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    PickupSlotId PickupSlotId
);
