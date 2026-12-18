using Waybill.SharedKernel;

namespace Waybill.Billing.Contracts;

/// <summary>
/// Asks Billing to reserve the price of a shipment with the payment provider. Billing answers with an
/// <see cref="IPaymentDecision"/>. Asking again for the same shipment repeats the decision.
/// </summary>
public sealed record AuthorizePayment(ShipmentId ShipmentId, Money Amount);
