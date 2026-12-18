using Waybill.SharedKernel;

namespace Waybill.Delivery.Contracts;

/// <summary>The shipment's delivery is cancelled and its pickup given back to the slot.</summary>
public sealed record PickupCancelled(ShipmentId ShipmentId);
