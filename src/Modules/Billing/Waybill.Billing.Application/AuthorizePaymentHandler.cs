using Waybill.Billing.Contracts;
using Waybill.Billing.Domain;
using Waybill.SharedKernel;

namespace Waybill.Billing.Application;

/// <summary>
/// Decides on another module's <see cref="AuthorizePayment"/> request. The authorised payment, or the
/// declined one, is saved before the decision is sent.
/// </summary>
/// <remarks>
/// The request is delivered at least once. A shipment that already has a payment gets the decision
/// that payment records. If the payment was not saved, the provider recognises the shipment and
/// repeats its own answer.
/// </remarks>
public sealed class AuthorizePaymentHandler(
    IPaymentRepository payments,
    PaymentAuthorizer paymentAuthorizer,
    IBillingUnitOfWork unitOfWork
)
{
    /// <summary>Why a payment that has already been released is not authorised again.</summary>
    public const string PaymentReleased = "The payment has already been released.";

    public async Task<IPaymentDecision> HandleAsync(
        AuthorizePayment request,
        CancellationToken cancellationToken
    )
    {
        var payment = await payments.FindByShipmentAsync(request.ShipmentId, cancellationToken);
        return payment is null
            ? await AuthorizeAsync(request, cancellationToken)
            : DecisionOf(payment);
    }

    private async Task<IPaymentDecision> AuthorizeAsync(
        AuthorizePayment request,
        CancellationToken cancellationToken
    )
    {
        var authorization = await paymentAuthorizer.AuthorizeAsync(
            request.ShipmentId,
            request.Amount,
            cancellationToken
        );
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return authorization switch
        {
            Payment payment => new PaymentAuthorized(payment.ShipmentId),
            RuleViolation refusal => new PaymentRefused(request.ShipmentId, refusal.Reason),
        };
    }

    private static IPaymentDecision DecisionOf(Payment payment) =>
        payment.Status switch
        {
            PaymentStatus.Authorized or PaymentStatus.Captured => new PaymentAuthorized(
                payment.ShipmentId
            ),
            PaymentStatus.Declined => new PaymentRefused(
                payment.ShipmentId,
                payment.DeclineReason!
            ),
            PaymentStatus.Voided => new PaymentRefused(payment.ShipmentId, PaymentReleased),
            _ => throw new InvalidOperationException(
                $"Payment {payment.Id} has the unknown status {payment.Status}."
            ),
        };
}
