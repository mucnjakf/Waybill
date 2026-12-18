using Waybill.SharedKernel;
using Waybill.Tracking.Domain;

namespace Waybill.Tracking.Application;

public interface ITrackingEventRepository
{
    /// <summary>The events of a shipment, oldest first.</summary>
    Task<IReadOnlyList<TrackingEvent>> ListAsync(
        TrackingNumber trackingNumber,
        CancellationToken cancellationToken
    );

    /// <summary>
    /// Records an event and saves it. Tracking events are only ever added, one at a time, so adding
    /// is the whole unit of work.
    /// </summary>
    Task AddAsync(TrackingEvent trackingEvent, CancellationToken cancellationToken);
}
