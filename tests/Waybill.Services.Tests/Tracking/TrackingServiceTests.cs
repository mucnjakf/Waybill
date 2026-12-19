using System.Net;
using System.Text.Json;
using Waybill.Delivery.Contracts;
using Waybill.Services.Tests.Support;
using Waybill.SharedKernel;
using Waybill.Shipments.Contracts;
using Waybill.Tracking.Api;
using Waybill.Tracking.Domain;

namespace Waybill.Services.Tests.Tracking;

/// <summary>
/// The service on its own: what it learns comes over the broker, as the other services publish it.
/// </summary>
public sealed class TrackingServiceTests(TrackingServiceFactory service)
{
    private static readonly DateTimeOffset Booked = new(2027, 1, 4, 9, 0, 0, TimeSpan.Zero);

    private readonly HttpClient _client = service.CreateClient();

    private readonly ShipmentId _shipmentId = ShipmentId.New(Booked);

    private readonly TrackingNumber _trackingNumber = TrackingNumber.New();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private ShipmentConfirmed Confirmed =>
        new(
            _shipmentId,
            _trackingNumber,
            new ContactDetails("ana.horvat@example.com", "ivo.ivic@example.com", "+385922222222"),
            Booked
        );

    private ParcelPickedUp PickedUp =>
        new(_shipmentId, _trackingNumber, "C11-1", Booked.AddHours(1));

    [Fact]
    public async Task The_timeline_lists_every_milestone_of_a_shipment()
    {
        await service.PublishAsync(Confirmed);
        await service.PublishAsync(PickedUp);
        await service.PublishAsync(
            new DeliveryAttemptFailed(
                _shipmentId,
                _trackingNumber,
                1,
                "Nobody at home",
                Booked.AddHours(2)
            )
        );
        await service.PublishAsync(
            new ParcelDelivered(_shipmentId, _trackingNumber, "Ivo Ivić", Booked.AddHours(3))
        );

        var timeline = await TimelineAsync(events: 4);

        timeline
            .Events.Select(e => e.Type)
            .Should()
            .Equal(
                TrackingEventType.Booked,
                TrackingEventType.PickedUp,
                TrackingEventType.DeliveryAttemptFailed,
                TrackingEventType.Delivered
            );
    }

    /// <summary>The two events come from different services, so either can arrive first.</summary>
    [Fact]
    public async Task The_timeline_is_in_the_order_of_the_milestones_not_of_their_arrival()
    {
        await service.PublishAsync(PickedUp);
        await TimelineAsync(events: 1);
        await service.PublishAsync(Confirmed);

        (await TimelineAsync(events: 2))
            .Events.Select(e => e.Type)
            .Should()
            .Equal(TrackingEventType.Booked, TrackingEventType.PickedUp);
    }

    [Theory]
    [InlineData("WB000000000000", HttpStatusCode.NotFound)]
    [InlineData("XX123", HttpStatusCode.BadRequest)]
    public async Task An_unknown_tracking_number_is_404_and_a_malformed_one_400(
        string trackingNumber,
        HttpStatusCode status
    )
    {
        using var response = await _client.GetAsync(
            $"/api/tracking/{trackingNumber}",
            Cancellation
        );

        response.StatusCode.Should().Be(status);
    }

    [Fact]
    public async Task The_document_describes_the_operation_of_the_service()
    {
        using var document = JsonDocument.Parse(
            await _client.GetStringAsync("/openapi/v1.json", Cancellation)
        );

        document
            .RootElement.GetProperty("paths")
            .EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject())
            .Select(operation => operation.Value.GetProperty("operationId").GetString())
            .Should()
            .Equal("GetTrackingTimeline");
    }

    private Task<TrackingTimelineResponse> TimelineAsync(int events) =>
        _client.EventuallyAsync<TrackingTimelineResponse>(
            $"/api/tracking/{_trackingNumber.Value}",
            timeline => timeline.Events.Count == events
        );
}
