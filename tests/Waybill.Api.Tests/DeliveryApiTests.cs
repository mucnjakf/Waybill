using System.Net;
using Waybill.Api.Tests.Support;
using Waybill.Delivery.Api;
using Waybill.Delivery.Domain;
using Waybill.Notifications.Api;
using Waybill.Notifications.Domain;
using Waybill.Shipments.Api;
using Waybill.Shipments.Domain;
using Waybill.Tracking.Api;
using Waybill.Tracking.Domain;

namespace Waybill.Api.Tests;

public sealed class DeliveryApiTests(ApiFactory factory)
{
    private readonly ApiClient _client = new(factory.CreateClient());

    [Fact]
    public async Task The_slots_of_the_area_serving_a_postal_code_are_listed_in_order()
    {
        var slots = await _client.GetAsync<List<PickupSlotResponse>>(
            "/api/delivery/pickup-slots?postalCode=10000&date=2027-01-04"
        );

        slots.Select(s => s.WindowStart).Should().Equal(PickupSlot.WindowStarts);
        slots.Should().OnlyContain(s => s.Area == 11 && s.Date == TestData.FirstPickupDate);
    }

    [Fact]
    public async Task A_shipment_goes_from_pickup_through_a_failed_attempt_to_delivery()
    {
        var shipment = await _client.BookAsync();
        var path = $"/api/delivery/shipments/{shipment.Id}";

        using var pickup = await _client.PostAsync(
            $"{path}/pickup",
            new ConfirmPickupRequest("C11-1")
        );
        using var failed = await _client.PostAsync(
            $"{path}/attempts",
            new RecordAttemptRequest(AttemptResult.Failed, null, "Nobody at home")
        );
        using var delivered = await _client.PostAsync(
            $"{path}/attempts",
            new RecordAttemptRequest(AttemptResult.Delivered, "Ivo Ivić", null)
        );

        pickup.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ApiClient.ReadAsync<DeliveryJobResponse>(pickup)).PickedUpBy.Should().Be("C11-1");
        failed.StatusCode.Should().Be(HttpStatusCode.OK);
        var job = await ApiClient.ReadAsync<DeliveryJobResponse>(delivered);
        job.Status.Should().Be(DeliveryStatus.Delivered);
        job.Attempts.Select(a => a.Successful).Should().Equal(false, true);

        await _client.EventuallyAsync<ShipmentResponse>($"/api/shipments/{shipment.Id}", s =>
            s.Status == ShipmentStatus.Delivered
        );
        (
            await _client.EventuallyAsync<TrackingTimelineResponse>(
                $"/api/tracking/{shipment.TrackingNumber}",
                timeline => timeline.Events.Count == 4
            )
        )
            .Events.Select(e => e.Type)
            .Should()
            .Equal(
                TrackingEventType.Booked,
                TrackingEventType.PickedUp,
                TrackingEventType.DeliveryAttemptFailed,
                TrackingEventType.Delivered
            );
        (
            await _client.EventuallyAsync<List<NotificationResponse>>(
                $"/api/notifications?shipmentId={shipment.Id}",
                notifications => notifications.Count == 4
            )
        )
            .Select(n => n.Template)
            .Should()
            .Equal(
                NotificationTemplate.BookingConfirmed,
                NotificationTemplate.ParcelPickedUp,
                NotificationTemplate.DeliveryAttemptFailed,
                NotificationTemplate.ParcelDelivered
            );
    }

    [Fact]
    public async Task A_shipment_to_a_locker_is_collected_with_the_code_the_recipient_was_sent()
    {
        using var booking = await _client.PostAsync(
            "/api/shipments",
            TestData.Booking(await _client.SenderSlotAsync()) with
            {
                LockerId = "L02-1",
            }
        );
        var shipment = await _client.EventuallyAsync<ShipmentResponse>(
            booking.Headers.Location!.ToString(),
            s => s.Status == ShipmentStatus.Confirmed
        );
        using var pickup = await _client.PostAsync(
            $"/api/delivery/shipments/{shipment.Id}/pickup",
            new ConfirmPickupRequest("C11-1")
        );

        using var placed = await _client.PostAsync(
            $"/api/delivery/shipments/{shipment.Id}/attempts",
            new RecordAttemptRequest(AttemptResult.PlacedInLocker, null, null)
        );
        var code = (
            await NotifiedAsync(shipment.Id, NotificationTemplate.ParcelInLocker)
        ).PickupCode!;
        using var malformed = await CollectAsync(shipment.Id, "12345");
        using var wrong = await CollectAsync(shipment.Id, code == "000000" ? "000001" : "000000");
        using var collected = await CollectAsync(shipment.Id, code);

        shipment.LockerId.Should().Be("L02-1");
        (await placed.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))
            .Should()
            .NotContain(code, "only the recipient may learn it");
        (await ApiClient.ReadAsync<DeliveryJobResponse>(placed))
            .Status.Should()
            .Be(DeliveryStatus.InLocker);
        malformed.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        wrong.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ApiClient.ReadAsync<DeliveryJobResponse>(collected))
            .Status.Should()
            .Be(DeliveryStatus.Delivered);
        await _client.EventuallyAsync<ShipmentResponse>($"/api/shipments/{shipment.Id}", s =>
            s.Status == ShipmentStatus.Delivered
        );
        await NotifiedAsync(shipment.Id, NotificationTemplate.ParcelDelivered);
    }

    [Fact]
    public async Task A_collection_for_an_unknown_shipment_is_404()
    {
        using var response = await CollectAsync(Guid.NewGuid(), "123456");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task An_attempt_before_pickup_conflicts()
    {
        var shipment = await _client.BookAsync();

        using var response = await _client.PostAsync(
            $"/api/delivery/shipments/{shipment.Id}/attempts",
            new RecordAttemptRequest(AttemptResult.Delivered, "Ivo Ivić", null)
        );

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task A_delivered_attempt_needs_a_receiver()
    {
        var shipment = await _client.BookAsync();

        using var response = await _client.PostAsync(
            $"/api/delivery/shipments/{shipment.Id}/attempts",
            new RecordAttemptRequest(AttemptResult.Delivered, null, null)
        );

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task A_pickup_with_an_invalid_courier_is_400_and_for_an_unknown_shipment_404()
    {
        var shipment = await _client.BookAsync();

        using var invalid = await _client.PostAsync(
            $"/api/delivery/shipments/{shipment.Id}/pickup",
            new ConfirmPickupRequest("courier-1")
        );
        using var unknown = await _client.PostAsync(
            $"/api/delivery/shipments/{Guid.NewGuid()}/pickup",
            new ConfirmPickupRequest("C11-1")
        );

        invalid.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        unknown.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task An_unknown_tracking_number_is_404()
    {
        using var response = await _client.GetAsync("/api/tracking/WB000000000000");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private Task<HttpResponseMessage> CollectAsync(Guid shipmentId, string pickupCode) =>
        _client.PostAsync(
            $"/api/delivery/shipments/{shipmentId}/collection",
            new CollectParcelsRequest(pickupCode)
        );

    private async Task<NotificationResponse> NotifiedAsync(
        Guid shipmentId,
        NotificationTemplate template
    ) =>
        (
            await _client.EventuallyAsync<List<NotificationResponse>>(
                $"/api/notifications?shipmentId={shipmentId}",
                notifications => notifications.Any(n => n.Template == template)
            )
        ).Single(n => n.Template == template);
}
