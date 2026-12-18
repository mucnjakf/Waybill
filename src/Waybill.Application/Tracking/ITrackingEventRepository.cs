using Waybill.Domain.Tracking;
using Waybill.SharedKernel;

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
