using System.Net;
using Waybill.AcceptanceTests.Contract;
using Waybill.AcceptanceTests.Support;

namespace Waybill.AcceptanceTests;

/// <summary>O8 list pickup slots, O9 confirm pickup and O10 record delivery attempt.</summary>
public sealed class DeliveryTests(WaybillSystem system)
{
    private readonly WaybillClient _client = system.CreateClient();

    [Fact]
    public async Task The_four_pickup_windows_of_the_area_serving_a_postal_code_are_listed()
    {
        var slots = await _client.GetAsync<List<PickupSlot>>(
            Paths.PickupSlots(TestData.SenderPostalCode, TestData.FirstPickupDate)
        );

        slots.Should().HaveCount(4);
        slots.Should().OnlyContain(s => s.Area == 11 && s.Date == TestData.FirstPickupDate);
        slots.Select(s => s.WindowStart).Should().BeInAscendingOrder();
    }

    [Fact]
    public async Task A_shipment_is_picked_up_fails_one_attempt_and_is_then_delivered()
    {
        var shipment = await _client.PickUpAsync(await _client.BookConfirmedAsync());
        await _client.EventuallyAsync<Payment>(Paths.Payment(shipment.Id), p =>
            p.Status == PaymentStatus.Captured
        );

        using var failed = await _client.PostAsync(
            Paths.Attempts(shipment.Id),
            new RecordAttemptRequest(AttemptResult.Failed, ReceivedBy: null, "Nobody at home")
        );
        using var delivered = await _client.PostAsync(
            Paths.Attempts(shipment.Id),
            new RecordAttemptRequest(AttemptResult.Delivered, "Ivo Ivić", Reason: null)
        );

        failed.StatusCode.Should().Be(HttpStatusCode.OK);
        delivered.StatusCode.Should().Be(HttpStatusCode.OK);
        var job = await WaybillClient.ReadAsync<DeliveryJob>(delivered);
        job.Status.Should().Be(DeliveryStatus.Delivered);
        job.PickedUpBy.Should().Be(TestData.Courier);
        job.Attempts.Select(a => a.Successful).Should().Equal(false, true);
        (
            await _client.EventuallyAsync<Shipment>(Paths.Shipment(shipment.Id), s =>
                s.Status == ShipmentStatus.Delivered
            )
        )
            .DeliveredAt.Should()
            .NotBeNull();
        (
            await _client.EventuallyAsync<TrackingTimeline>(
                Paths.Timeline(shipment.TrackingNumber),
                t => t.Events.Count == 4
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
    }

    [Fact]
    public async Task Each_step_of_the_delivery_is_announced_on_the_agreed_channel()
    {
        var shipment = await _client.PickUpAsync(await _client.BookConfirmedAsync());
        using var failed = await _client.PostAsync(
            Paths.Attempts(shipment.Id),
            new RecordAttemptRequest(AttemptResult.Failed, ReceivedBy: null, "Nobody at home")
        );
        using var delivered = await _client.PostAsync(
            Paths.Attempts(shipment.Id),
            new RecordAttemptRequest(AttemptResult.Delivered, "Ivo Ivić", Reason: null)
        );

        var notifications = await _client.EventuallyAsync<List<Notification>>(
            Paths.Notifications(shipment.Id),
            n => n.Count == 4
        );

        notifications
            .Select(n => (n.Template, n.Channel, n.Recipient))
            .Should()
            .BeEquivalentTo([
                (
                    NotificationTemplate.BookingConfirmed,
                    NotificationChannel.Email,
                    TestData.Sender.Email
                ),
                (
                    NotificationTemplate.ParcelPickedUp,
                    NotificationChannel.Email,
                    TestData.Recipient.Email
                ),
                (
                    NotificationTemplate.DeliveryAttemptFailed,
                    NotificationChannel.Sms,
                    TestData.Recipient.Phone
                ),
                (
                    NotificationTemplate.ParcelDelivered,
                    NotificationChannel.Email,
                    TestData.Sender.Email
                ),
            ]);
        notifications.Should().OnlyContain(n => n.Status == NotificationStatus.Sent);
    }

    [Fact]
    public async Task An_attempt_before_pickup_conflicts()
    {
        var shipment = await _client.BookConfirmedAsync();

        using var response = await _client.PostAsync(
            Paths.Attempts(shipment.Id),
            new RecordAttemptRequest(AttemptResult.Delivered, "Ivo Ivić", Reason: null)
        );

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task A_pickup_by_an_invalid_courier_is_400_and_of_an_unknown_shipment_404()
    {
        var shipment = await _client.BookConfirmedAsync();

        using var invalid = await _client.PostAsync(
            Paths.Pickup(shipment.Id),
            new ConfirmPickupRequest("courier-1")
        );
        using var unknown = await _client.PostAsync(
            Paths.Pickup(Guid.NewGuid()),
            new ConfirmPickupRequest(TestData.Courier)
        );

        invalid.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        unknown.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
