using Waybill.BuildingBlocks.Api;
using Waybill.Pricing.Application;
using Waybill.SharedKernel;

namespace Waybill.Pricing.Api;

public sealed record QuoteRequest(
    RouteEndpointDto From,
    RouteEndpointDto To,
    ServiceLevel ServiceLevel,
    IReadOnlyList<QuoteParcelDto> Parcels,
    bool ToLocker = false
)
{
    internal GetQuoteQuery? ToQuery(RequestErrors errors)
    {
        var from = From.ToRouteEndpoint("from", errors);
        var to = To.ToRouteEndpoint("to", errors);
        var parcels = QuoteParcelDto.ToSpecs(Parcels, "parcels", errors);
        return (from, to, parcels) is ({ } f, { } t, { } p)
            ? new GetQuoteQuery
            {
                From = f,
                To = t,
                ServiceLevel = ServiceLevel,
                Parcels = p,
                ToLocker = ToLocker,
            }
            : null;
    }
}
