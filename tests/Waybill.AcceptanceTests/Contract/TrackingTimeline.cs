namespace Waybill.AcceptanceTests.Contract;

public sealed record TrackingTimeline(string TrackingNumber, IReadOnlyList<TrackingEvent> Events);
