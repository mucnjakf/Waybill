using System.Net;
using Waybill.AcceptanceTests.Contract;
using Waybill.AcceptanceTests.Support;

namespace Waybill.AcceptanceTests;

/// <summary>O4 cancel shipment and its compensation.</summary>
public sealed class CancellationTests(WaybillSystem system)
{
    private readonly WaybillClient _client = system.CreateClient();

    [Fact]
    public async Task Cancelling_voids_the_payment_releases_the_slot_and_tells_the_sender()
    {
        var sender = TestData.Sender with
        {
            Address = TestData.Sender.Address with { PostalCode = TestData.IsolatedPostalCode },
        };
        var slot = await _client.FirstSlotAsync(TestData.IsolatedPostalCode);
        var shipment = await _client.BookAsync(TestData.Booking(slot.Id, sender));
        shipment.Status.Should().Be(ShipmentStatus.Confirmed);
        await _client.EventuallyAsync<Payment>(Paths.Payment(shipment.Id), p =>
            p.Status == PaymentStatus.Authorized
        );
        (await _client.SlotAsync(slot.Id, TestData.IsolatedPostalCode))
            .Available.Should()
            .Be(slot.Available - 1);

        using var response = await _client.PostAsync(Paths.Cancel(shipment.Id));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await WaybillClient.ReadAsync<Shipment>(response))
            .Status.Should()
            .Be(ShipmentStatus.Cancelled);
        await _client.EventuallyAsync<Payment>(Paths.Payment(shipment.Id), p =>
            p.Status == PaymentStatus.Voided
        );
        await _client.EventuallyAsync<List<PickupSlot>>(
            Paths.PickupSlots(TestData.IsolatedPostalCode, TestData.FirstPickupDate),
            slots => slots.Single(s => s.Id == slot.Id).Available == slot.Available
        );
        await _client.EventuallyAsync<TrackingTimeline>(
            Paths.Timeline(shipment.TrackingNumber),
            t => t.Events.Any(e => e.Type == TrackingEventType.Cancelled)
        );
        await _client.EventuallyAsync<List<Notification>>(Paths.Notifications(shipment.Id), n =>
            n.Any(x =>
                x.Template == NotificationTemplate.BookingCancelled && x.Recipient == sender.Email
            )
        );
    }

    [Fact]
    public async Task A_cancelled_shipment_cannot_be_cancelled_again()
    {
        var shipment = await _client.BookConfirmedAsync();
        using var first = await _client.PostAsync(Paths.Cancel(shipment.Id));

        using var second = await _client.PostAsync(Paths.Cancel(shipment.Id));

        first.StatusCode.Should().Be(HttpStatusCode.OK);
        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task A_picked_up_shipment_can_no_longer_be_cancelled()
    {
        var shipment = await _client.PickUpAsync(await _client.BookConfirmedAsync());

        using var response = await _client.PostAsync(Paths.Cancel(shipment.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Cancelling_an_unknown_shipment_is_404()
    {
        using var response = await _client.PostAsync(Paths.Cancel(Guid.NewGuid()));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
