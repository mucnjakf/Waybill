using Waybill.Domain.Tracking;
using Waybill.SharedKernel;

namespace Waybill.Application.Tracking;

/// <summary>The public history of a shipment, oldest event first.</summary>
public sealed record TrackingTimeline(
    TrackingNumber TrackingNumber,
    IReadOnlyList<TrackingEvent> Events
);
