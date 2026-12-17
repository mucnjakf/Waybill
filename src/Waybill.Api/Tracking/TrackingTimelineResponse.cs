using Waybill.Application.Tracking;

namespace Waybill.Api.Tracking;

public sealed record TrackingTimelineResponse(
    string TrackingNumber,
    IReadOnlyList<TrackingEventResponse> Events
)
{
    public static TrackingTimelineResponse From(TrackingTimeline timeline) =>
        new(timeline.TrackingNumber.Value, [.. timeline.Events.Select(TrackingEventResponse.From)]);
}
