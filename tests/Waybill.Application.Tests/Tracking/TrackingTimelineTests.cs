using Waybill.Application.Tests.Support;
using Waybill.Delivery.Contracts;
using Waybill.SharedKernel;
using Waybill.Shipments.Contracts;
using Waybill.Tracking.Application;
using Waybill.Tracking.Domain;

namespace Waybill.Application.Tests.Tracking;

public sealed class TrackingTimelineTests
{
    private readonly Scenario _scenario = new();

    [Fact]
    public async Task The_timeline_lists_the_milestones_of_a_shipment_in_order()
    {
        var trackingNumber = TrackingNumber.New();
        var shipmentId = ShipmentId.New(TestData.Now);
        var updater = _scenario.TrackingTimelineUpdater();

        await updater.HandleAsync(
            new ShipmentConfirmed(
                shipmentId,
                trackingNumber,
                new ContactDetails(
                    TestData.Sender.Email,
                    TestData.Recipient.Email,
                    TestData.Recipient.Phone
                ),
                TestData.Now
            ),
            CancellationToken.None
        );
        await updater.HandleAsync(
            new ParcelPickedUp(shipmentId, trackingNumber, "C11-2", TestData.Now.AddHours(1)),
            CancellationToken.None
        );
        await updater.HandleAsync(
            new DeliveryAttemptFailed(
                shipmentId,
                trackingNumber,
                1,
                "Nobody at home",
                TestData.Now.AddHours(5)
            ),
            CancellationToken.None
        );
        await updater.HandleAsync(
            new ParcelDelivered(shipmentId, trackingNumber, "Ivo Ivić", TestData.Now.AddDays(1)),
            CancellationToken.None
        );

        var timeline = await new GetTrackingTimeline(_scenario.TrackingEvents).ExecuteAsync(
            trackingNumber,
            CancellationToken.None
        );

        timeline.Should().NotBeNull();
        timeline!
            .Events.Select(e => e.Type)
            .Should()
            .Equal(
                TrackingEventType.Booked,
                TrackingEventType.PickedUp,
                TrackingEventType.DeliveryAttemptFailed,
                TrackingEventType.Delivered
            );
        timeline.Events[1].Description.Should().Contain("C11-2");
        timeline.Events[2].Description.Should().Be("Delivery attempt 1 failed: Nobody at home");
        _scenario.TrackingEvents.All.Should().HaveCount(4);
    }

    [Fact]
    public async Task The_timeline_names_the_locker_but_not_the_code()
    {
        var shipmentId = ShipmentId.New(TestData.Now);
        var trackingNumber = TrackingNumber.New();
        var updater = _scenario.TrackingTimelineUpdater();

        await updater.HandleAsync(
            new ParcelPlacedInLocker(
                shipmentId,
                trackingNumber,
                TestData.Locker,
                "123456",
                TestData.Now
            ),
            CancellationToken.None
        );
        await updater.HandleAsync(
            new ParcelCollected(shipmentId, trackingNumber, TestData.Locker, TestData.Now),
            CancellationToken.None
        );

        var events = _scenario.TrackingEvents.All;
        events
            .Select(e => e.Type)
            .Should()
            .Equal(TrackingEventType.PlacedInLocker, TrackingEventType.CollectedFromLocker);
        events
            .Should()
            .OnlyContain(e => e.Description.Contains("L02-1") && !e.Description.Contains("123456"));
    }

    [Fact]
    public async Task A_cancellation_is_part_of_the_timeline()
    {
        var trackingNumber = TrackingNumber.New();

        await _scenario
            .TrackingTimelineUpdater()
            .HandleAsync(
                new ShipmentCancelled(ShipmentId.New(TestData.Now), trackingNumber, TestData.Now),
                CancellationToken.None
            );

        _scenario
            .TrackingEvents.All.Should()
            .ContainSingle()
            .Which.Type.Should()
            .Be(TrackingEventType.Cancelled);
    }

    [Fact]
    public async Task A_tracking_number_without_events_has_no_timeline() =>
        (
            await new GetTrackingTimeline(_scenario.TrackingEvents).ExecuteAsync(
                TrackingNumber.New(),
                CancellationToken.None
            )
        )
            .Should()
            .BeNull();
}
