using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Waybill.Api.Common;
using Waybill.Api.Pricing;
using Waybill.Domain.Common;
using Waybill.Domain.Pricing;
using Waybill.Pricing.Contracts;

namespace Waybill.Pricing.Service.Tests;

public sealed class PricingServiceTests(PricingServiceFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly HttpClient _client = factory.CreateClient();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_quote_is_itemised_per_parcel()
    {
        using var response = await QuoteAsync("HR", new(0.5m, 10, 10, 10), new(4m, 40, 30, 20));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var quote = await response.Content.ReadFromJsonAsync<QuoteResponse>(Json, Cancellation);
        quote!.Zone.Should().Be(TariffZone.Local);
        quote.Lines.Select(line => line.Amount.Amount).Should().Equal(2.98m, 5.53m);
        quote.Total.Should().Be(new MoneyDto(8.51m, "EUR"));
    }

    [Fact]
    public async Task An_invalid_quote_request_is_400_and_names_every_field()
    {
        using var response = await QuoteAsync("Croatia", new QuoteParcelDto(31m, 10, 10, 10));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(
            Json,
            Cancellation
        );
        problem!.Errors.Keys.Should().BeEquivalentTo("from.country", "parcels[0]");
    }

    [Fact]
    public async Task The_service_creates_the_reference_tariffs_in_its_own_database()
    {
        var tariffs = await TariffsAsync(_client);

        tariffs
            .Should()
            .Equal(TariffCatalog.Default().Select(TariffResponse.From), "in order of their number");
    }

    [Fact]
    public async Task Starting_again_on_the_same_database_adds_nothing()
    {
        await using var restarted = factory.WithWebHostBuilder(_ => { });

        var tariffs = await TariffsAsync(restarted.CreateClient());

        tariffs.Should().HaveCount(TariffCatalog.Default().Count);
    }

    [Fact]
    public async Task Another_application_gets_the_total_for_a_shipment()
    {
        using var response = await QuoteShipmentAsync(new ParcelMeasurements(2m, 30, 20, 10));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<ShipmentQuote>(Json, Cancellation))
            .Should()
            .Be(
                new ShipmentQuote(6.00m, Currency.Eur),
                "2 kg, Standard, Regional costs 5.00 × 1.20"
            );
    }

    [Fact]
    public async Task A_shipment_with_an_invalid_parcel_is_400()
    {
        using var response = await QuoteShipmentAsync(new ParcelMeasurements(31m, 30, 20, 10));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task The_service_reports_that_it_is_healthy()
    {
        using var response = await _client.GetAsync("/health", Cancellation);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private Task<HttpResponseMessage> QuoteShipmentAsync(ParcelMeasurements parcel) =>
        _client.PostAsJsonAsync(
            "/internal/quotes",
            new QuoteShipment(
                new RoutePoint("10000", "HR"),
                new RoutePoint("21000", "HR"),
                ServiceLevel.Standard,
                [parcel]
            ),
            Json,
            Cancellation
        );

    private Task<HttpResponseMessage> QuoteAsync(string country, params QuoteParcelDto[] parcels) =>
        _client.PostAsJsonAsync(
            "/api/pricing/quotes",
            new QuoteRequest(
                new RouteEndpointDto("10000", country),
                new RouteEndpointDto("10430", "HR"),
                ServiceLevel.Economy,
                parcels
            ),
            Json,
            Cancellation
        );

    private static async Task<List<TariffResponse>> TariffsAsync(HttpClient client) =>
        (
            await client.GetFromJsonAsync<List<TariffResponse>>(
                "/api/pricing/tariffs",
                Json,
                Cancellation
            )
        )!;
}
