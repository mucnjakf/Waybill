using Waybill.SharedKernel;

namespace Waybill.Billing.Contracts;

/// <summary>
/// Billing's answer to <see cref="AuthorizePayment"/>: <see cref="PaymentAuthorized"/> or
/// <see cref="PaymentRefused"/>.
/// </summary>
public interface IPaymentDecision
{
    ShipmentId ShipmentId { get; }
}
