using Waybill.SharedKernel;

namespace Waybill.Delivery.Contracts;

/// <summary>The pickup is reserved and Delivery holds the shipment's delivery job.</summary>
public sealed record PickupScheduled(ShipmentId ShipmentId) : IPickupDecision;
