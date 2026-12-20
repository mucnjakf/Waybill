using Waybill.Api.Common;
using Waybill.Application.Pricing;
using Waybill.Domain.Common;

namespace Waybill.Api.Pricing;

public sealed record QuoteRequest(
    RouteEndpointDto From,
    RouteEndpointDto To,
    ServiceLevel ServiceLevel,
    IReadOnlyList<ParcelDto> Parcels,
    bool ToLocker = false
)
{
    internal GetQuoteQuery? ToQuery(RequestErrors errors)
    {
        var from = From.ToRouteEndpoint("from", errors);
        var to = To.ToRouteEndpoint("to", errors);
        var parcels = ParcelDto.ToSpecs(Parcels, "parcels", errors);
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
