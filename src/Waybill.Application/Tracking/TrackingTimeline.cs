using Waybill.Domain.Common;
using Waybill.Domain.Tracking;

namespace Waybill.Application.Tracking;

/// <summary>The public history of a shipment, oldest event first.</summary>
public sealed record TrackingTimeline(
    TrackingNumber TrackingNumber,
    IReadOnlyList<TrackingEvent> Events
);
