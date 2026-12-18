using Waybill.SharedKernel;

namespace Waybill.Delivery.Contracts;

/// <summary>
/// Nothing is reserved for the shipment, because the slot is full. The reason is meant for the
/// customer.
/// </summary>
public sealed record PickupRefused(ShipmentId ShipmentId, string Reason) : IPickupDecision;
