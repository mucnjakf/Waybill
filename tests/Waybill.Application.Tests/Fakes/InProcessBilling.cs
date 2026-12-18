using Waybill.Billing.Application;
using Waybill.Billing.Contracts;
using Waybill.SharedKernel;
using Waybill.Shipments.Application;

namespace Waybill.Application.Tests.Fakes;

/// <summary>
/// The Billing module's own request handlers, called directly instead of through the message bus.
/// </summary>
internal sealed class InProcessBilling(
    AuthorizePaymentHandler authorizePayment,
    VoidPaymentHandler voidPayment
) : IBilling
{
    public Task<Result<PaymentAuthorized>> AuthorizeAsync(
        AuthorizePayment request,
        CancellationToken cancellationToken
    ) => authorizePayment.HandleAsync(request, cancellationToken);

    public Task VoidAsync(VoidPayment request, CancellationToken cancellationToken) =>
        voidPayment.HandleAsync(request, cancellationToken);
}
