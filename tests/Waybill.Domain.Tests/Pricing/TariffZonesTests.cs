using Waybill.Domain.Common;
using Waybill.Domain.Pricing;

namespace Waybill.Domain.Tests.Pricing;

public sealed class TariffZonesTests
{
    [Theory]
    [InlineData("10000", "10430", TariffZone.Local)]
    [InlineData("10000", "21000", TariffZone.Regional)]
    [InlineData("10000", "31000", TariffZone.Regional)]
    [InlineData("10000", "42000", TariffZone.National)]
    [InlineData("51000", "10000", TariffZone.National)]
    public void Domestic_zones_depend_on_how_far_apart_the_postal_regions_are(
        string fromPostalCode,
        string toPostalCode,
        TariffZone expected
    ) =>
        TariffZones
            .Between(Endpoint(fromPostalCode, "HR"), Endpoint(toPostalCode, "HR"))
            .Should()
            .Be(expected);

    [Fact]
    public void A_route_between_countries_is_international() =>
        TariffZones
            .Between(Endpoint("10000", "HR"), Endpoint("10000", "SI"))
            .Should()
            .Be(TariffZone.International);

    private static RouteEndpoint Endpoint(string postalCode, string country) =>
        new(PostalCode.From(postalCode), CountryCode.From(country));
}
