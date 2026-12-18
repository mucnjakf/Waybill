using Waybill.Tracking.Domain;

namespace Waybill.Tracking.Api;

public sealed record TrackingEventResponse(
    TrackingEventType Type,
    string Description,
    DateTimeOffset OccurredAt
)
{
    public static TrackingEventResponse From(TrackingEvent trackingEvent) =>
        new(trackingEvent.Type, trackingEvent.Description, trackingEvent.OccurredAt);
}
