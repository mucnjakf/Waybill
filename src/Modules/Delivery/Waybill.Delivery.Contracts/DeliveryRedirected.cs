using Waybill.SharedKernel;

namespace Waybill.Delivery.Contracts;

/// <summary>The shipment's delivery is assigned to the area of its new postal code.</summary>
public sealed record DeliveryRedirected(ShipmentId ShipmentId);
