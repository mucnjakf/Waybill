using Waybill.Application.Shipments;
using Waybill.Pricing.Contracts;
using Waybill.SharedKernel;
using Wolverine;

namespace Waybill.Infrastructure.Modules;

/// <summary>
/// Sends Shipments' quote requests to the Pricing module over the in-process message bus. Wolverine
/// runs Pricing's handler inline and returns its answer; no other reference to Pricing is needed.
/// </summary>
internal sealed class PricingRequests(IMessageBus bus) : IPricing
{
    public Task<Result<ShipmentQuote>> QuoteAsync(
        QuoteShipment request,
        CancellationToken cancellationToken
    ) => bus.InvokeAsync<Result<ShipmentQuote>>(request, cancellationToken);
}
