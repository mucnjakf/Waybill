using Waybill.SharedKernel;

namespace Waybill.Delivery.Contracts;

/// <summary>
/// Asks Delivery to cancel a shipment's delivery and give its pickup back to the slot. The answer is
/// a <see cref="Result{T}"/> of <see cref="PickupCancelled"/>, or the reason the delivery cannot be
/// cancelled: once the parcels are picked up, it can no longer be. Asking again for a cancelled delivery
/// gives the same answer.
/// </summary>
public sealed record CancelPickup(ShipmentId ShipmentId);
