using Waybill.SharedKernel;

namespace Waybill.Delivery.Contracts;

/// <summary>Delivery's answer to <see cref="CancelPickup"/>.</summary>
/// <param name="ShipmentId">The shipment whose delivery was to be cancelled.</param>
/// <param name="RefusalReason">
/// Null if the delivery is cancelled. Once the parcels are picked up, it can no longer be.
/// </param>
public sealed record PickupCancellation(ShipmentId ShipmentId, string? RefusalReason);
