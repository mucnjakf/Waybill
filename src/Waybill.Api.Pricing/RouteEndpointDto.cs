using Waybill.Api.Common;
using Waybill.Domain.Common;
using RouteEndpoint = Waybill.Domain.Pricing.RouteEndpoint;

namespace Waybill.Api.Pricing;

public sealed record RouteEndpointDto(string PostalCode, string Country)
{
    internal RouteEndpoint? ToRouteEndpoint(string field, RequestErrors errors)
    {
        var postalCode = errors.Valid(
            $"{field}.postalCode",
            Domain.Common.PostalCode.Create(PostalCode)
        );
        var country = errors.Valid($"{field}.country", CountryCode.Create(Country));
        return (postalCode, country) is ({ } p, { } c) ? new RouteEndpoint(p, c) : null;
    }
}
