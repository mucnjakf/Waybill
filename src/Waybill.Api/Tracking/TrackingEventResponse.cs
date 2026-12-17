using Waybill.Domain.Tracking;

namespace Waybill.Api.Tracking;

public sealed record TrackingEventResponse(
    TrackingEventType Type,
    string Description,
    DateTimeOffset OccurredAt
)
{
    public static TrackingEventResponse From(TrackingEvent trackingEvent) =>
        new(trackingEvent.Type, trackingEvent.Description, trackingEvent.OccurredAt);
}
