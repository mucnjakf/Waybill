using System.Net;
using Waybill.Api.Tests.Support;
using Waybill.Pricing.Api;
using Waybill.Pricing.Domain;
using Waybill.SharedKernel;

namespace Waybill.Api.Tests;

public sealed class PricingApiTests(ApiFactory factory)
{
    private readonly ApiClient _client = new(factory.CreateClient());

    [Fact]
    public async Task A_quote_is_itemised_per_parcel()
    {
        using var response = await _client.PostAsync(
            "/api/pricing/quotes",
            new QuoteRequest(
                new RouteEndpointDto("10000", "HR"),
                new RouteEndpointDto("10430", "HR"),
                ServiceLevel.Economy,
                [new QuoteParcelDto(0.5m, 10, 10, 10), new QuoteParcelDto(4m, 40, 30, 20)]
            )
        );

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var quote = await ApiClient.ReadAsync<QuoteResponse>(response);
        quote.Zone.Should().Be(TariffZone.Local);
        quote.Lines.Select(l => l.Amount.Amount).Should().Equal(2.98m, 5.53m);
        quote.Total.Should().Be(new BuildingBlocks.Api.MoneyDto(8.51m, "EUR"));
    }

    [Fact]
    public async Task A_quote_to_a_locker_has_a_discount()
    {
        using var response = await _client.PostAsync(
            "/api/pricing/quotes",
            new QuoteRequest(
                new RouteEndpointDto("10000", "HR"),
                new RouteEndpointDto("10430", "HR"),
                ServiceLevel.Economy,
                [new QuoteParcelDto(0.5m, 10, 10, 10)],
                ToLocker: true
            )
        );

        var quote = await ApiClient.ReadAsync<QuoteResponse>(response);
        quote.Lines.Select(l => l.Amount.Amount).Should().Equal(2.98m, -0.30m);
    }

    [Fact]
    public async Task The_tariff_table_has_every_combination()
    {
        var tariffs = await _client.GetAsync<List<TariffResponse>>("/api/pricing/tariffs");

        tariffs.Should().HaveCount(TariffCatalog.Default().Count);
        tariffs.Should().OnlyContain(t => t.Price.Currency == "EUR");
    }
}
