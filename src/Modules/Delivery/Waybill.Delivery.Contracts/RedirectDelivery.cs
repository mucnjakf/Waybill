using Waybill.SharedKernel;

namespace Waybill.Delivery.Contracts;

/// <summary>
/// Asks Delivery to deliver a shipment to another postal code. The sender waits for the answer, a
/// <see cref="DeliveryRedirection"/>. Asking again gives the same answer.
/// </summary>
/// <param name="ShipmentId">The shipment to redirect.</param>
/// <param name="DeliveryPostalCode">Where the parcels are to be delivered instead.</param>
/// <param name="ValidUntil">
/// When the sender stops waiting. Delivery does not act on the request after that, however long it
/// was held up.
/// </param>
public sealed record RedirectDelivery(
    ShipmentId ShipmentId,
    PostalCode DeliveryPostalCode,
    DateTimeOffset ValidUntil
);
