namespace Waybill.AcceptanceTests.Contract;

public sealed record TrackingEvent(
    TrackingEventType Type,
    string Description,
    DateTimeOffset OccurredAt
);
