using Waybill.Pricing.Application;
using Waybill.Pricing.Contracts;
using Waybill.SharedKernel;
using Waybill.Shipments.Application;

namespace Waybill.Application.Tests.Fakes;

/// <summary>
/// The Pricing module's own request handler on the reference tariffs, called directly instead of
/// through the message bus.
/// </summary>
internal sealed class InProcessPricing : IPricing
{
    private readonly QuoteShipmentHandler _handler = new(new GetQuote(new InMemoryTariffs()));

    public Task<Result<ShipmentQuote>> QuoteAsync(
        QuoteShipment request,
        CancellationToken cancellationToken
    ) => _handler.HandleAsync(request, cancellationToken);
}
