using Waybill.SharedKernel;

namespace Waybill.Delivery.Contracts;

/// <summary>
/// Asks Delivery to deliver a shipment to another postal code. The answer is a
/// <see cref="Result{T}"/> of <see cref="DeliveryRedirected"/>, or the reason the delivery cannot be
/// redirected: once the parcels are picked up, it can no longer be. Asking again gives the same answer.
/// </summary>
public sealed record RedirectDelivery(ShipmentId ShipmentId, PostalCode DeliveryPostalCode);
