using System.Net;
using Microsoft.AspNetCore.Mvc;
using Waybill.Api.Billing;
using Waybill.Api.Shipments;
using Waybill.Api.Tests.Support;
using Waybill.Domain.Billing;
using Waybill.Domain.Shipments;

namespace Waybill.Api.Tests;

public sealed class ShipmentApiTests(ApiFactory factory)
{
    private readonly ApiClient _client = new(factory.CreateClient());

    [Fact]
    public async Task Booking_answers_202_with_the_status_and_where_to_poll()
    {
        using var response = await _client.PostAsync(
            "/api/shipments",
            TestData.Booking(await _client.SenderSlotAsync())
        );

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var shipment = await ApiClient.ReadAsync<ShipmentResponse>(response);
        shipment.Status.Should().Be(ShipmentStatus.Confirmed);
        shipment.TrackingNumber.Should().StartWith("WB");
        shipment.Price.Should().Be(new Common.MoneyDto(6.00m, "EUR"));
        response
            .Headers.Location.Should()
            .Be(new Uri($"/api/shipments/{shipment.Id}", UriKind.Relative));

        var polled = await _client.GetAsync<ShipmentResponse>(
            response.Headers.Location!.ToString()
        );
        polled.Should().BeEquivalentTo(shipment);
    }

    [Fact]
    public async Task A_declined_payment_still_answers_202_with_the_rejection()
    {
        var shipment = await _client.BookAsync(FakePricing.DeclinedWeightKg);

        shipment.Status.Should().Be(ShipmentStatus.Rejected);
        shipment.RejectionReason.Should().Be("Card expired");
        shipment.RejectedAt.Should().NotBeNull();
        (await _client.GetAsync<PaymentResponse>($"/api/billing/payments/{shipment.Id}"))
            .Status.Should()
            .Be(PaymentStatus.Declined);
    }

    [Fact]
    public async Task A_booking_without_an_answer_from_pricing_is_503()
    {
        using var response = await _client.PostAsync(
            "/api/shipments",
            TestData.Booking(await _client.SenderSlotAsync(), FakePricing.UnavailableWeightKg)
        );

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await ApiClient.ReadAsync<ProblemDetails>(response)).Status.Should().Be(503);
    }

    [Fact]
    public async Task An_unknown_pickup_slot_is_refused_with_422()
    {
        using var response = await _client.PostAsync(
            "/api/shipments",
            TestData.Booking(Guid.NewGuid())
        );

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await ApiClient.ReadAsync<ProblemDetails>(response))
            .Detail.Should()
            .Contain("does not exist");
    }

    [Fact]
    public async Task An_unknown_shipment_is_404()
    {
        using var response = await _client.GetAsync($"/api/shipments/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task Cancelling_answers_the_cancelled_shipment_and_a_second_cancel_conflicts()
    {
        var shipment = await _client.BookAsync();

        using var first = await _client.PostAsync($"/api/shipments/{shipment.Id}/cancel");
        using var second = await _client.PostAsync($"/api/shipments/{shipment.Id}/cancel");

        first.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ApiClient.ReadAsync<ShipmentResponse>(first))
            .Status.Should()
            .Be(ShipmentStatus.Cancelled);
        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await _client.GetAsync<PaymentResponse>($"/api/billing/payments/{shipment.Id}"))
            .Status.Should()
            .Be(PaymentStatus.Voided);
    }

    [Fact]
    public async Task Cancelling_an_unknown_shipment_is_404()
    {
        using var response = await _client.PostAsync($"/api/shipments/{Guid.NewGuid()}/cancel");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task An_unknown_payment_is_404()
    {
        using var response = await _client.GetAsync($"/api/billing/payments/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
