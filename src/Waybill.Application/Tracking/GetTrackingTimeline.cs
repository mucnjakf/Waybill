using Waybill.Domain.Common;

namespace Waybill.Application.Tracking;

/// <summary>
/// O1: the tracking timeline of a shipment. A tracking number without events is unknown to the
/// public: shipments get their first event when they are confirmed.
/// </summary>
public sealed class GetTrackingTimeline(ITrackingEventRepository trackingEvents)
{
    public async Task<TrackingTimeline?> ExecuteAsync(
        TrackingNumber trackingNumber,
        CancellationToken cancellationToken
    )
    {
        var events = await trackingEvents.ListAsync(trackingNumber, cancellationToken);
        return events.Count == 0 ? null : new TrackingTimeline(trackingNumber, events);
    }
}
