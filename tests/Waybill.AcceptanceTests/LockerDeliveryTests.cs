using System.Net;
using Waybill.AcceptanceTests.Contract;
using Waybill.AcceptanceTests.Support;

namespace Waybill.AcceptanceTests;

/// <summary>
/// F3: a shipment can be delivered to a parcel locker, from which the recipient collects it with a
/// code.
/// </summary>
public sealed class LockerDeliveryTests(WaybillSystem system)
{
    private const string Locker = "L02-1";

    private readonly WaybillClient _client = system.CreateClient();

    [Fact]
    public async Task A_quote_to_a_locker_has_a_discount_of_10_percent_as_its_last_line()
    {
        using var response = await _client.PostAsync(
            Paths.Quotes,
            new QuoteRequest(
                new RouteEndpoint("10000", "HR"),
                new RouteEndpoint("21000", "HR"),
                ServiceLevel.Standard,
                [TestData.SmallParcel, new Parcel(12m, 40, 40, 40)],
                ToLocker: true
            )
        );

        var quote = await WaybillClient.ReadAsync<Quote>(response);
        quote
            .Lines.Select(line => line.Amount)
            .Should()
            .Equal(new Money(6.00m, "EUR"), new Money(16.80m, "EUR"), new Money(-2.28m, "EUR"));
        quote.Total.Should().Be(new Money(20.52m, "EUR"));
    }

    [Fact]
    public async Task A_booking_to_a_locker_keeps_the_locker_and_is_charged_the_lower_price()
    {
        var shipment = await BookToLockerAsync();

        shipment.LockerId.Should().Be(Locker);
        shipment.Price.Should().Be(new Money(5.40m, "EUR"));
        var payment = await _client.EventuallyAsync<Payment>(Paths.Payment(shipment.Id), p =>
            p.Status == PaymentStatus.Authorized
        );
        payment.Amount.Should().Be(shipment.Price);
    }

    [Fact]
    public async Task The_recipient_gets_a_code_by_sms_and_collects_the_parcels_with_it()
    {
        var shipment = await _client.PickUpAsync(await BookToLockerAsync());

        var placed = await PlaceInLockerAsync(shipment.Id);
        var code = await PickupCodeAsync(shipment.Id);
        using var response = await CollectAsync(shipment.Id, code);

        placed.Status.Should().Be(DeliveryStatus.InLocker);
        code.Should().MatchRegex("^[0-9]{6}$");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await WaybillClient.ReadAsync<DeliveryJob>(response))
            .Status.Should()
            .Be(DeliveryStatus.Delivered);
        await _client.EventuallyAsync<Shipment>(Paths.Shipment(shipment.Id), s =>
            s.Status == ShipmentStatus.Delivered
        );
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
                TrackingEventType.PlacedInLocker,
                TrackingEventType.CollectedFromLocker
            );
        await _client.EventuallyAsync<List<Notification>>(Paths.Notifications(shipment.Id), n =>
            n.Any(x =>
                x.Template == NotificationTemplate.ParcelDelivered
                && x.Recipient == TestData.Sender.Email
            )
        );
    }

    [Fact]
    public async Task A_wrong_code_conflicts_and_the_parcels_stay_in_the_locker()
    {
        var shipment = await _client.PickUpAsync(await BookToLockerAsync());
        await PlaceInLockerAsync(shipment.Id);
        var code = await PickupCodeAsync(shipment.Id);
        var wrongCode = code == "000000" ? "000001" : "000000";

        using var wrong = await CollectAsync(shipment.Id, wrongCode);
        using var right = await CollectAsync(shipment.Id, code);

        wrong.StatusCode.Should().Be(HttpStatusCode.Conflict);
        right.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Parcels_are_handed_over_only_in_the_way_that_was_booked()
    {
        var toTheDoor = await _client.PickUpAsync(await _client.BookConfirmedAsync());
        var toLocker = await _client.PickUpAsync(await BookToLockerAsync());

        using var doorInLocker = await AttemptAsync(toTheDoor.Id, AttemptResult.PlacedInLocker);
        using var lockerAtDoor = await AttemptAsync(
            toLocker.Id,
            AttemptResult.Delivered,
            "Ivo Ivić"
        );

        doorInLocker.StatusCode.Should().Be(HttpStatusCode.Conflict);
        lockerAtDoor.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task A_booking_with_an_invalid_locker_is_400()
    {
        var slot = await _client.FirstSlotAsync(TestData.SenderPostalCode);

        using var response = await _client.PostAsync(
            Paths.Shipments,
            TestData.Booking(slot.Id) with
            {
                LockerId = "locker-1",
            }
        );

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private async Task<Shipment> BookToLockerAsync()
    {
        var slot = await _client.FirstSlotAsync(TestData.SenderPostalCode);
        var shipment = await _client.BookAsync(
            TestData.Booking(slot.Id) with
            {
                LockerId = Locker,
            }
        );
        shipment.Status.Should().Be(ShipmentStatus.Confirmed);
        return shipment;
    }

    private async Task<DeliveryJob> PlaceInLockerAsync(Guid shipmentId)
    {
        using var response = await AttemptAsync(shipmentId, AttemptResult.PlacedInLocker);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return await WaybillClient.ReadAsync<DeliveryJob>(response);
    }

    private Task<HttpResponseMessage> AttemptAsync(
        Guid shipmentId,
        AttemptResult outcome,
        string? receivedBy = null
    ) =>
        _client.PostAsync(
            Paths.Attempts(shipmentId),
            new RecordAttemptRequest(outcome, receivedBy, Reason: null)
        );

    private Task<HttpResponseMessage> CollectAsync(Guid shipmentId, string code) =>
        _client.PostAsync(Paths.Collection(shipmentId), new CollectRequest(code));

    private async Task<string> PickupCodeAsync(Guid shipmentId)
    {
        var notifications = await _client.EventuallyAsync<List<Notification>>(
            Paths.Notifications(shipmentId),
            n => n.Any(x => x.Template == NotificationTemplate.ParcelInLocker)
        );
        var message = notifications.Single(n => n.Template == NotificationTemplate.ParcelInLocker);
        message.Channel.Should().Be(NotificationChannel.Sms);
        message.Recipient.Should().Be(TestData.Recipient.Phone);
        return message.PickupCode!;
    }
}
