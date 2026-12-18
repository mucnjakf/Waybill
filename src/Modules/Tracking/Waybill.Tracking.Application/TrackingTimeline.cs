using Waybill.SharedKernel;
using Waybill.Tracking.Domain;

namespace Waybill.Tracking.Application;

/// <summary>The public history of a shipment, oldest event first.</summary>
public sealed record TrackingTimeline(
    TrackingNumber TrackingNumber,
    IReadOnlyList<TrackingEvent> Events
);
