using Waybill.Domain.Common;
using Waybill.Domain.Tracking;

namespace Waybill.Application.Tracking;

public interface ITrackingEventRepository
{
    /// <summary>The events of a shipment, oldest first.</summary>
    Task<IReadOnlyList<TrackingEvent>> ListAsync(
        TrackingNumber trackingNumber,
        CancellationToken cancellationToken
    );

    void Add(TrackingEvent trackingEvent);
}
