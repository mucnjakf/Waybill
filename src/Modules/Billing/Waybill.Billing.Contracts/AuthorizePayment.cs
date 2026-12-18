using Waybill.SharedKernel;

namespace Waybill.Billing.Contracts;

/// <summary>
/// Asks Billing to reserve the price of a shipment with the payment provider. The answer is a
/// <see cref="Result{T}"/> of <see cref="PaymentAuthorized"/>, or the reason to reject the shipment.
/// </summary>
public sealed record AuthorizePayment(ShipmentId ShipmentId, Money Amount);
