using Waybill.SharedKernel;

namespace Waybill.Delivery.Contracts;

/// <summary>
/// Asks Delivery to cancel a shipment's delivery and give its pickup back to the slot. The sender
/// waits for the answer, a <see cref="PickupCancellation"/>. Asking again for a cancelled delivery
/// gives the same answer.
/// </summary>
/// <param name="ShipmentId">The shipment whose delivery is to be cancelled.</param>
/// <param name="ValidUntil">
/// When the sender stops waiting. Delivery does not act on the request after that, however long it
/// was held up.
/// </param>
public sealed record CancelPickup(ShipmentId ShipmentId, DateTimeOffset ValidUntil);
