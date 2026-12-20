using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Waybill.BuildingBlocks.Api;
using Waybill.Pricing.Api;
using Waybill.Pricing.Domain;
using Waybill.SharedKernel;

namespace Waybill.Services.Tests.Pricing;

public sealed class PricingServiceTests(PricingServiceFactory service)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly HttpClient _client = service.CreateClient();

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
    public async Task A_quote_to_a_locker_has_a_discount()
    {
        using var response = await _client.PostAsJsonAsync(
            "/api/pricing/quotes",
            new QuoteRequest(
                new RouteEndpointDto("10000", "HR"),
                new RouteEndpointDto("10430", "HR"),
                ServiceLevel.Economy,
                [new QuoteParcelDto(0.5m, 10, 10, 10)],
                ToLocker: true
            ),
            Json,
            Cancellation
        );

        var quote = await response.Content.ReadFromJsonAsync<QuoteResponse>(Json, Cancellation);
        quote!.Lines.Select(line => line.Amount.Amount).Should().Equal(2.98m, -0.30m);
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
        (await TariffsAsync(_client))
            .Should()
            .Equal(TariffCatalog.Default().Select(TariffResponse.From), "in order of their number");
    }

    [Fact]
    public async Task Starting_again_on_the_same_database_adds_nothing()
    {
        await using var restarted = service.WithWebHostBuilder(_ => { });

        (await TariffsAsync(restarted.CreateClient()))
            .Should()
            .HaveCount(TariffCatalog.Default().Count);
    }

    /// <summary>The JSON is fixed here as text: it is what another service sends and reads.</summary>
    [Fact]
    public async Task Another_service_gets_the_total_for_a_shipment()
    {
        using var response = await QuoteShipmentAsync(
            """
            {"from":{"postalCode":"10000","country":"HR"},"to":{"postalCode":"21000","country":"HR"},
             "serviceLevel":"Standard","parcels":[
               {"weightKg":0.5,"lengthCm":20,"widthCm":15,"heightCm":5},
               {"weightKg":4,"lengthCm":40,"widthCm":30,"heightCm":20}]}
            """
        );

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Cancellation))
            .Should()
            .Be("""{"amount":12.00,"currency":"Eur"}""");
    }

    [Fact]
    public async Task Another_service_gets_the_discounted_total_for_a_shipment_to_a_locker()
    {
        using var response = await QuoteShipmentAsync(
            """
            {"from":{"postalCode":"10000","country":"HR"},"to":{"postalCode":"21000","country":"HR"},
             "serviceLevel":"Standard","toLocker":true,"parcels":[
               {"weightKg":0.5,"lengthCm":20,"widthCm":15,"heightCm":5}]}
            """
        );

        (await response.Content.ReadAsStringAsync(Cancellation))
            .Should()
            .Be("""{"amount":3.78,"currency":"Eur"}""");
    }

    [Theory]
    [InlineData("1000", 2)]
    [InlineData("10000", 31)]
    public async Task A_shipment_with_an_invalid_value_is_400(string postalCode, int weightKg)
    {
        using var response = await QuoteShipmentAsync(
            $$"""
            {"from":{"postalCode":"{{postalCode}}","country":"HR"},"to":{"postalCode":"21000","country":"HR"},
             "serviceLevel":"Standard","parcels":[
               {"weightKg":{{weightKg}},"lengthCm":20,"widthCm":15,"heightCm":5}]}
            """
        );

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task The_document_describes_the_operations_of_the_service()
    {
        using var document = JsonDocument.Parse(
            await _client.GetStringAsync("/openapi/v1.json", Cancellation)
        );

        document
            .RootElement.GetProperty("paths")
            .EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject())
            .Select(operation => operation.Value.GetProperty("operationId").GetString())
            .Should()
            .BeEquivalentTo("GetQuote", "ListTariffs", "QuoteShipment");
    }

    private async Task<HttpResponseMessage> QuoteShipmentAsync(string json)
    {
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        return await _client.PostAsync("/internal/quotes", content, Cancellation);
    }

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
