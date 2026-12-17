using System.Net;
using Waybill.AcceptanceTests.Contract;
using Waybill.AcceptanceTests.Support;

namespace Waybill.AcceptanceTests;

/// <summary>O3 book shipment and the booking saga, observed through O2, O7, O1 and O11.</summary>
public sealed class BookingTests(WaybillSystem system)
{
    private readonly WaybillClient _client = system.CreateClient();

    [Fact]
    public async Task A_booking_is_accepted_with_its_location_and_a_status_to_poll()
    {
        var slot = await _client.FirstSlotAsync(TestData.SenderPostalCode);

        using var response = await _client.PostAsync(Paths.Shipments, TestData.Booking(slot.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var shipment = await WaybillClient.ReadAsync<Shipment>(response);
        shipment.Status.Should().BeOneOf(ShipmentStatus.Pending, ShipmentStatus.Confirmed);
        shipment.TrackingNumber.Should().MatchRegex("^WB[0-9]{12}$");
        response.Headers.Location!.OriginalString.Should().EndWith(Paths.Shipment(shipment.Id));
    }

    [Fact]
    public async Task A_confirmed_booking_is_charged_the_quoted_price_and_its_payment_authorised()
    {
        var quote = await QuoteAsync(TestData.Booking(Guid.Empty));

        var shipment = await _client.BookConfirmedAsync();

        shipment.Price.Should().Be(quote.Total);
        shipment.ConfirmedAt.Should().NotBeNull();
        var payment = await _client.EventuallyAsync<Payment>(Paths.Payment(shipment.Id), p =>
            p.Status == PaymentStatus.Authorized
        );
        payment.Amount.Should().Be(shipment.Price);
    }

    [Fact]
    public async Task A_confirmed_booking_is_tracked_and_confirmed_to_the_sender_by_email()
    {
        var shipment = await _client.BookConfirmedAsync();

        var timeline = await _client.EventuallyAsync<TrackingTimeline>(
            Paths.Timeline(shipment.TrackingNumber),
            t => t.Events.Count > 0
        );
        var notifications = await _client.EventuallyAsync<List<Notification>>(
            Paths.Notifications(shipment.Id),
            n => n.Count > 0
        );

        timeline.Events.Select(e => e.Type).Should().Equal(TrackingEventType.Booked);
        notifications
            .Should()
            .ContainSingle()
            .Which.Should()
            .Match<Notification>(n =>
                n.Template == NotificationTemplate.BookingConfirmed
                && n.Channel == NotificationChannel.Email
                && n.Recipient == TestData.Sender.Email
                && n.Status == NotificationStatus.Sent
            );
    }

    [Fact]
    public async Task A_declined_payment_rejects_the_booking_with_the_providers_reason()
    {
        var slot = await _client.FirstSlotAsync(TestData.SenderPostalCode);

        var shipment = await _client.BookAsync(TestData.DeclinedBooking(slot.Id));

        shipment.Status.Should().Be(ShipmentStatus.Rejected);
        shipment.RejectedAt.Should().NotBeNull();
        var payment = await _client.GetAsync<Payment>(Paths.Payment(shipment.Id));
        payment.Status.Should().Be(PaymentStatus.Declined);
        payment.DeclineReason.Should().NotBeNullOrWhiteSpace();
        shipment.RejectionReason.Should().Be(payment.DeclineReason);
    }

    [Fact]
    public async Task A_booking_without_parcels_is_400_with_a_problem_description()
    {
        var slot = await _client.FirstSlotAsync(TestData.SenderPostalCode);

        using var response = await _client.PostAsync(
            Paths.Shipments,
            TestData.Booking(slot.Id) with
            {
                Parcels = [],
            }
        );

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }

    private async Task<Quote> QuoteAsync(BookShipmentRequest booking)
    {
        using var response = await _client.PostAsync(
            Paths.Quotes,
            new QuoteRequest(
                new RouteEndpoint(
                    booking.Sender.Address.PostalCode,
                    booking.Sender.Address.Country
                ),
                new RouteEndpoint(
                    booking.Recipient.Address.PostalCode,
                    booking.Recipient.Address.Country
                ),
                booking.ServiceLevel,
                booking.Parcels
            )
        );
        return await WaybillClient.ReadAsync<Quote>(response);
    }
}
