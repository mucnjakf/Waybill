using Waybill.BuildingBlocks.Api;
using Waybill.SharedKernel;
using RouteEndpoint = Waybill.Pricing.Domain.RouteEndpoint;

namespace Waybill.Pricing.Api;

public sealed record RouteEndpointDto(string PostalCode, string Country)
{
    internal RouteEndpoint? ToRouteEndpoint(string field, RequestErrors errors)
    {
        var postalCode = errors.Valid(
            $"{field}.postalCode",
            SharedKernel.PostalCode.Create(PostalCode)
        );
        var country = errors.Valid($"{field}.country", CountryCode.Create(Country));
        return (postalCode, country) is ({ } p, { } c) ? new RouteEndpoint(p, c) : null;
    }
}
