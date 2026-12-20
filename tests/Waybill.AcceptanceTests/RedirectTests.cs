using System.Net;
using Waybill.AcceptanceTests.Contract;
using Waybill.AcceptanceTests.Support;

namespace Waybill.AcceptanceTests;

/// <summary>F2: the delivery address can be changed until the parcels are picked up.</summary>
public sealed class RedirectTests(WaybillSystem system)
{
    /// <summary>In delivery area 12; the original address of the recipient is in area 2.</summary>
    private static readonly Address NewAddress = new("Kapucinska 5", "Osijek", "31000", "HR");

    private readonly WaybillClient _client = system.CreateClient();

    [Fact]
    public async Task A_redirect_changes_the_address_the_delivery_area_and_the_timeline()
    {
        var shipment = await _client.BookConfirmedAsync();

        using var response = await RedirectAsync(shipment.Id, NewAddress);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var redirected = await WaybillClient.ReadAsync<Shipment>(response);
        redirected.Recipient.Should().Be(TestData.Recipient with { Address = NewAddress });
        redirected.Price.Should().Be(shipment.Price, "the price was agreed at the booking");
        (
            await _client.EventuallyAsync<TrackingTimeline>(
                Paths.Timeline(shipment.TrackingNumber),
                t => t.Events.Count == 2
            )
        )
            .Events.Select(e => e.Type)
            .Should()
            .Equal(TrackingEventType.Booked, TrackingEventType.Redirected);
        (await PickUpAsync(shipment.Id)).DeliveryArea.Should().Be(12);
        (await _client.GetAsync<Shipment>(Paths.Shipment(shipment.Id)))
            .Recipient.Address.Should()
            .Be(NewAddress);
    }

    [Fact]
    public async Task Without_a_redirect_the_delivery_area_is_that_of_the_recipient()
    {
        var shipment = await _client.BookConfirmedAsync();

        (await PickUpAsync(shipment.Id)).DeliveryArea.Should().Be(2);
    }

    [Fact]
    public async Task A_picked_up_shipment_can_no_longer_be_redirected()
    {
        var shipment = await _client.PickUpAsync(await _client.BookConfirmedAsync());

        using var response = await RedirectAsync(shipment.Id, NewAddress);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await _client.GetAsync<Shipment>(Paths.Shipment(shipment.Id)))
            .Recipient.Should()
            .Be(TestData.Recipient);
    }

    [Fact]
    public async Task A_redirect_to_an_invalid_address_is_400_and_of_an_unknown_shipment_404()
    {
        var shipment = await _client.BookConfirmedAsync();

        using var invalid = await RedirectAsync(shipment.Id, NewAddress with { PostalCode = "31" });
        using var unknown = await RedirectAsync(Guid.NewGuid(), NewAddress);

        invalid.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        unknown.StatusCode.Should().Be(HttpStatusCode.NotFound);
        unknown.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }

    private Task<HttpResponseMessage> RedirectAsync(Guid shipmentId, Address address) =>
        _client.PostAsync(Paths.Redirect(shipmentId), new RedirectRequest(address));

    private async Task<DeliveryJob> PickUpAsync(Guid shipmentId)
    {
        using var response = await _client.PostAsync(
            Paths.Pickup(shipmentId),
            new ConfirmPickupRequest(TestData.Courier)
        );
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return await WaybillClient.ReadAsync<DeliveryJob>(response);
    }
}
