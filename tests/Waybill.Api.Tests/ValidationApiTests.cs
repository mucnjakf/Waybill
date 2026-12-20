using System.Net;
using Microsoft.AspNetCore.Http;
using Waybill.Api.Tests.Support;
using Waybill.SharedKernel;
using Waybill.Shipments.Api;

namespace Waybill.Api.Tests;

/// <summary>Malformed requests are refused with 400 before any use case runs.</summary>
public sealed class ValidationApiTests(ApiFactory factory)
{
    private readonly ApiClient _client = new(factory.CreateClient());

    [Fact]
    public async Task Every_invalid_field_of_a_booking_is_reported_at_once()
    {
        var request = TestData.Booking(Guid.NewGuid()) with
        {
            Sender = TestData.Sender with
            {
                Email = "not-an-email",
                Address = TestData.Sender.Address with { PostalCode = "1000" },
            },
            Recipient = TestData.Recipient with { Name = " " },
            Parcels = [new ParcelDto(31m, 30, 20, 10), new ParcelDto(1m, 0, 20, 10)],
            LockerId = "locker-1",
        };

        var errors = await InvalidAsync("/api/shipments", request);

        errors
            .Keys.Should()
            .BeEquivalentTo(
                "sender.email",
                "sender.address.postalCode",
                "recipient.name",
                "parcels[0]",
                "parcels[1]",
                "lockerId"
            );
    }

    [Fact]
    public async Task A_booking_without_parcels_is_invalid() =>
        (
            await InvalidAsync(
                "/api/shipments",
                TestData.Booking(Guid.NewGuid()) with
                {
                    Parcels = [],
                }
            )
        )
            .Keys.Should()
            .Equal("parcels");

    [Fact]
    public async Task A_booking_to_a_malformed_locker_is_invalid() =>
        (
            await InvalidAsync(
                "/api/shipments",
                TestData.Booking(Guid.NewGuid()) with
                {
                    LockerId = "L2-1",
                }
            )
        )
            .Keys.Should()
            .Equal("lockerId");

    [Theory]
    [InlineData("""{"sender":null}""")]
    [InlineData("""{"serviceLevel":1}""")]
    [InlineData("""{"serviceLevel":"Overnight"}""")]
    public async Task A_body_that_does_not_match_the_contract_is_400(string json)
    {
        using var response = await _client.PostJsonAsync("/api/shipments", json);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task A_malformed_tracking_number_is_400()
    {
        using var response = await _client.GetAsync("/api/tracking/XX123");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task A_malformed_postal_code_for_pickup_slots_is_400()
    {
        using var response = await _client.GetAsync(
            "/api/delivery/pickup-slots?postalCode=abc&date=2027-01-04"
        );

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task A_quote_with_an_invalid_route_is_400()
    {
        var errors = await InvalidAsync(
            "/api/pricing/quotes",
            new Pricing.Api.QuoteRequest(
                new Pricing.Api.RouteEndpointDto("10000", "Croatia"),
                new Pricing.Api.RouteEndpointDto("21000", "HR"),
                ServiceLevel.Economy,
                [new Pricing.Api.QuoteParcelDto(1m, 10, 10, 10)]
            )
        );

        errors.Keys.Should().Equal("from.country");
    }

    private async Task<IDictionary<string, string[]>> InvalidAsync<T>(string path, T body)
    {
        using var response = await _client.PostAsync(path, body);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        return (await ApiClient.ReadAsync<HttpValidationProblemDetails>(response)).Errors;
    }
}
