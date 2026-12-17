using System.Net;
using Waybill.AcceptanceTests.Contract;
using Waybill.AcceptanceTests.Support;

namespace Waybill.AcceptanceTests;

/// <summary>O5 get quote and O6 list tariffs.</summary>
public sealed class PricingTests(WaybillSystem system)
{
    private readonly WaybillClient _client = system.CreateClient();

    [Fact]
    public async Task The_tariff_table_has_five_weight_bands_for_every_service_level_and_zone()
    {
        var tariffs = await _client.GetAsync<List<Tariff>>(Paths.Tariffs);

        tariffs.Should().HaveCount(60);
        tariffs
            .GroupBy(t => (t.ServiceLevel, t.Zone))
            .Should()
            .HaveCount(12)
            .And.OnlyContain(group => group.Count() == 5);
    }

    [Fact]
    public async Task A_quote_prices_each_parcel_by_its_weight_band_and_the_zone_of_the_route()
    {
        using var response = await _client.PostAsync(
            Paths.Quotes,
            new QuoteRequest(
                new RouteEndpoint("10000", "HR"),
                new RouteEndpoint("21000", "HR"),
                ServiceLevel.Standard,
                [TestData.SmallParcel, new Parcel(12m, 40, 40, 40)]
            )
        );

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var quote = await WaybillClient.ReadAsync<Quote>(response);
        quote.Zone.Should().Be(TariffZone.Regional);
        quote
            .Lines.Select(line => line.Amount)
            .Should()
            .Equal(new Money(6.00m, "EUR"), new Money(16.80m, "EUR"));
        quote.Total.Should().Be(new Money(22.80m, "EUR"));
    }

    [Fact]
    public async Task A_quote_between_countries_is_international()
    {
        using var response = await _client.PostAsync(
            Paths.Quotes,
            new QuoteRequest(
                new RouteEndpoint("10000", "HR"),
                new RouteEndpoint("10117", "DE"),
                ServiceLevel.Express,
                [TestData.HeavyParcel]
            )
        );

        var quote = await WaybillClient.ReadAsync<Quote>(response);
        quote.Zone.Should().Be(TariffZone.International);
        quote.Total.Should().Be(new Money(49.28m, "EUR"));
    }

    [Fact]
    public async Task A_quote_with_an_invalid_postal_code_is_400()
    {
        using var response = await _client.PostAsync(
            Paths.Quotes,
            new QuoteRequest(
                new RouteEndpoint("1000", "HR"),
                new RouteEndpoint("21000", "HR"),
                ServiceLevel.Standard,
                [TestData.SmallParcel]
            )
        );

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
