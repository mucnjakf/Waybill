using System.Net;
using Waybill.AcceptanceTests.Contract;
using Waybill.AcceptanceTests.Support;

namespace Waybill.AcceptanceTests;

/// <summary>The read operations O1, O2, O7, O8 and O11 for resources that do not exist.</summary>
public sealed class LookupTests(WaybillSystem system)
{
    private readonly WaybillClient _client = system.CreateClient();

    [Fact]
    public async Task An_unknown_shipment_payment_or_tracking_number_is_404()
    {
        using var shipment = await _client.GetAsync(Paths.Shipment(Guid.NewGuid()));
        using var payment = await _client.GetAsync(Paths.Payment(Guid.NewGuid()));
        using var timeline = await _client.GetAsync(Paths.Timeline("WB999999999999"));

        shipment.StatusCode.Should().Be(HttpStatusCode.NotFound);
        payment.StatusCode.Should().Be(HttpStatusCode.NotFound);
        timeline.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task A_malformed_tracking_number_or_postal_code_is_400()
    {
        using var timeline = await _client.GetAsync(Paths.Timeline("12345"));
        using var slots = await _client.GetAsync(
            Paths.PickupSlots("ABCDE", TestData.FirstPickupDate)
        );

        timeline.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        slots.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task An_unknown_shipment_has_no_notifications()
    {
        var notifications = await _client.GetAsync<List<Notification>>(
            Paths.Notifications(Guid.NewGuid())
        );

        notifications.Should().BeEmpty();
    }
}
