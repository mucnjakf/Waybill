using Waybill.SharedKernel;

namespace Waybill.Billing.Contracts;

/// <summary>The price of the shipment is reserved; Billing holds the authorised payment.</summary>
public sealed record PaymentAuthorized(ShipmentId ShipmentId) : IPaymentDecision;
