using Waybill.SharedKernel;

namespace Waybill.Delivery.Contracts;

/// <summary>Delivery's answer to <see cref="RedirectDelivery"/>.</summary>
/// <param name="ShipmentId">The shipment that was to be redirected.</param>
/// <param name="RefusalReason">
/// Null if the shipment is redirected. Once the parcels are picked up, it can no longer be.
/// </param>
public sealed record DeliveryRedirection(ShipmentId ShipmentId, string? RefusalReason);
