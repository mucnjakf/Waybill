using Waybill.Billing.Contracts;
using Waybill.Billing.Domain;
using Waybill.SharedKernel;

namespace Waybill.Billing.Application;

/// <summary>
/// Answers another module's <see cref="AuthorizePayment"/> request. The authorised payment, or the
/// declined one, is saved before the answer is returned.
/// </summary>
public sealed class AuthorizePaymentHandler(
    PaymentAuthorizer paymentAuthorizer,
    IBillingUnitOfWork unitOfWork
)
{
    public async Task<Result<PaymentAuthorized>> HandleAsync(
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
            Payment => new PaymentAuthorized(request.ShipmentId),
            RuleViolation refusal => refusal,
        };
    }
}
