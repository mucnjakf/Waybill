using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Waybill.Delivery.Contracts;
using Waybill.SharedKernel;
using Waybill.Shipments.Api;
using Waybill.Shipments.Domain;

namespace Waybill.Services.Tests.Shipments;

public sealed class ShipmentsServiceTests(ShipmentsServiceFactory service)
{
    private static readonly AddressDto NewAddress = new("Kapucinska 5", "Osijek", "31000", "HR");

    private readonly ShipmentsClient _client = new(service.CreateClient());

    [Fact]
    public async Task Booking_answers_202_with_the_status_and_where_to_poll()
    {
        using var response = await _client.PostAsync(
            "/api/shipments",
            TestData.Booking(FakeDelivery.FreeSlot)
        );

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var shipment = await ShipmentsClient.ReadAsync<ShipmentResponse>(response);
        shipment.Status.Should().Be(ShipmentStatus.Pending);
        shipment.TrackingNumber.Should().StartWith("WB");
        shipment.Price.Should().Be(new BuildingBlocks.Api.MoneyDto(6.00m, "EUR"));
        response
            .Headers.Location.Should()
            .Be(new Uri($"/api/shipments/{shipment.Id}", UriKind.Relative));

        var polled = await _client.ShipmentInAsync(ShipmentStatus.Confirmed, shipment.Id);
        polled
            .Should()
            .BeEquivalentTo(shipment, options =>
                options.Excluding(s => s.Status).Excluding(s => s.ConfirmedAt)
            );
        polled.ConfirmedAt.Should().BeOnOrAfter(shipment.CreatedAt);
    }

    [Fact]
    public async Task A_declined_payment_ends_in_a_rejection_with_the_reason()
    {
        var shipment = await _client.BookAsync(
            TestData.Booking(FakeDelivery.FreeSlot, FakePricing.DeclinedWeightKg)
        );

        shipment.Status.Should().Be(ShipmentStatus.Rejected);
        shipment.RejectionReason.Should().Be("Card expired");
        shipment.RejectedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task A_full_slot_ends_in_a_rejection_with_the_reason()
    {
        var shipment = await _client.BookAsync(TestData.Booking(FakeDelivery.FullSlot));

        shipment.Status.Should().Be(ShipmentStatus.Rejected);
        shipment.RejectionReason.Should().Be("The slot is full.");
    }

    [Fact]
    public async Task A_booking_without_an_answer_from_pricing_is_503()
    {
        using var response = await _client.PostAsync(
            "/api/shipments",
            TestData.Booking(FakeDelivery.FreeSlot, FakePricing.UnavailableWeightKg)
        );

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await ShipmentsClient.ReadAsync<ProblemDetails>(response)).Status.Should().Be(503);
    }

    [Fact]
    public async Task A_booking_without_an_answer_from_delivery_is_503()
    {
        using var response = await _client.PostAsync(
            "/api/shipments",
            TestData.Booking(FakeDelivery.UnansweredSlot)
        );

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task An_unknown_pickup_slot_is_refused_with_422()
    {
        using var response = await _client.PostAsync(
            "/api/shipments",
            TestData.Booking(FakeDelivery.UnknownSlot)
        );

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await ShipmentsClient.ReadAsync<ProblemDetails>(response))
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
    public async Task Redirecting_answers_the_shipment_with_its_new_address()
    {
        var shipment = await _client.BookAsync(TestData.Booking(FakeDelivery.FreeSlot));

        using var response = await RedirectAsync(shipment.Id);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ShipmentsClient.ReadAsync<ShipmentResponse>(response))
            .Recipient.Should()
            .Be(TestData.Recipient with { Address = NewAddress });
    }

    [Fact]
    public async Task A_redirect_delivery_refuses_is_409()
    {
        var shipment = await _client.BookAsync(TestData.Booking(FakeDelivery.StartedSlot));

        using var response = await RedirectAsync(shipment.Id);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task A_redirect_without_an_answer_from_delivery_is_503_and_changes_nothing()
    {
        var shipment = await _client.BookAsync(TestData.Booking(FakeDelivery.SilentSlot));

        using var response = await RedirectAsync(shipment.Id);

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await _client.ShipmentAsync(shipment.Id)).Should().BeEquivalentTo(shipment);
    }

    [Fact]
    public async Task Redirecting_an_unknown_shipment_is_404()
    {
        using var response = await RedirectAsync(Guid.NewGuid());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Cancelling_answers_the_cancelled_shipment_and_a_second_cancel_conflicts()
    {
        var shipment = await _client.BookAsync(TestData.Booking(FakeDelivery.FreeSlot));

        using var first = await _client.PostAsync($"/api/shipments/{shipment.Id}/cancel");
        using var second = await _client.PostAsync($"/api/shipments/{shipment.Id}/cancel");

        first.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ShipmentsClient.ReadAsync<ShipmentResponse>(first))
            .Status.Should()
            .Be(ShipmentStatus.Cancelled);
        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task A_cancellation_delivery_refuses_is_409()
    {
        var shipment = await _client.BookAsync(TestData.Booking(FakeDelivery.StartedSlot));

        using var response = await _client.PostAsync($"/api/shipments/{shipment.Id}/cancel");

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task A_cancellation_without_an_answer_from_delivery_is_503_and_changes_nothing()
    {
        var shipment = await _client.BookAsync(TestData.Booking(FakeDelivery.SilentSlot));

        using var response = await _client.PostAsync($"/api/shipments/{shipment.Id}/cancel");

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await _client.ShipmentAsync(shipment.Id)).Should().BeEquivalentTo(shipment);
    }

    [Fact]
    public async Task A_pickup_reported_by_delivery_moves_the_shipment()
    {
        var shipment = await _client.BookAsync(TestData.Booking(FakeDelivery.FreeSlot));

        await service.PublishAsync(
            new ParcelPickedUp(
                ShipmentId.From(shipment.Id),
                TrackingNumber.From(shipment.TrackingNumber),
                "C11-1",
                shipment.CreatedAt
            )
        );

        await _client.ShipmentInAsync(ShipmentStatus.PickedUp, shipment.Id);
    }

    [Fact]
    public async Task Cancelling_an_unknown_shipment_is_404()
    {
        using var response = await _client.PostAsync($"/api/shipments/{Guid.NewGuid()}/cancel");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task The_document_describes_the_operations_of_the_service()
    {
        using var response = await _client.GetAsync("/openapi/v1.json");
        using var document = await ShipmentsClient.ReadAsync<JsonDocument>(response);

        document
            .RootElement.GetProperty("paths")
            .EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject())
            .Select(operation => operation.Value.GetProperty("operationId").GetString())
            .Should()
            .BeEquivalentTo("GetShipment", "BookShipment", "RedirectShipment", "CancelShipment");
    }

    private Task<HttpResponseMessage> RedirectAsync(Guid shipmentId) =>
        _client.PostAsync(
            $"/api/shipments/{shipmentId}/redirect",
            new RedirectShipmentRequest(NewAddress)
        );
}
