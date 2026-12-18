using Waybill.SharedKernel;

namespace Waybill.Billing.Contracts;

/// <summary>
/// No price is reserved for the shipment: the provider declined or could not be reached. The reason
/// is meant for the customer.
/// </summary>
public sealed record PaymentRefused(ShipmentId ShipmentId, string Reason) : IPaymentDecision;
