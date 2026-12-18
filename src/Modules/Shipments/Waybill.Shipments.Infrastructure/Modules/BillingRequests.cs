using Waybill.Billing.Contracts;
using Waybill.SharedKernel;
using Waybill.Shipments.Application;
using Wolverine;

namespace Waybill.Shipments.Infrastructure.Modules;

/// <summary>
/// Sends Shipments' payment requests to the Billing module over the in-process message bus. Wolverine
/// runs Billing's handlers inline and returns their answers; no other reference to Billing is needed.
/// </summary>
internal sealed class BillingRequests(IMessageBus bus) : IBilling
{
    public Task<Result<PaymentAuthorized>> AuthorizeAsync(
        AuthorizePayment request,
        CancellationToken cancellationToken
    ) => bus.InvokeAsync<Result<PaymentAuthorized>>(request, cancellationToken);

    public Task VoidAsync(VoidPayment request, CancellationToken cancellationToken) =>
        bus.InvokeAsync(request, cancellationToken);
}
