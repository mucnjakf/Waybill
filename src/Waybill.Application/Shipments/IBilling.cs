using Waybill.Billing.Contracts;
using Waybill.SharedKernel;

namespace Waybill.Application.Shipments;

/// <summary>The Billing module, as Shipments uses it: through its public contract only.</summary>
public interface IBilling
{
    /// <returns>The authorised payment, or the reason to reject the shipment.</returns>
    Task<Result<PaymentAuthorized>> AuthorizeAsync(
        AuthorizePayment request,
        CancellationToken cancellationToken
    );

    Task VoidAsync(VoidPayment request, CancellationToken cancellationToken);
}
