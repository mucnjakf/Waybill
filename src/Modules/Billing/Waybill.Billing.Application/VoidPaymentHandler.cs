using Waybill.Billing.Contracts;
using Waybill.Billing.Domain;

namespace Waybill.Billing.Application;

/// <summary>Answers another module's <see cref="VoidPayment"/> request.</summary>
public sealed class VoidPaymentHandler(
    IPaymentRepository payments,
    PaymentAuthorizer paymentAuthorizer,
    IBillingUnitOfWork unitOfWork
)
{
    public async Task HandleAsync(VoidPayment request, CancellationToken cancellationToken)
    {
        var payment = await payments.FindByShipmentAsync(request.ShipmentId, cancellationToken);
        if (payment is not { Status: PaymentStatus.Authorized })
        {
            return;
        }

        await paymentAuthorizer.VoidAsync(payment, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
