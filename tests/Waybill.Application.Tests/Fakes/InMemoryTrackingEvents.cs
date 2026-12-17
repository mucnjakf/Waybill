using Waybill.Application.Tracking;
using Waybill.Domain.Common;
using Waybill.Domain.Tracking;

namespace Waybill.Application.Tests.Fakes;

internal sealed class InMemoryTrackingEvents : ITrackingEventRepository
{
    private readonly List<TrackingEvent> _events = [];

    public IReadOnlyList<TrackingEvent> All => _events;

    public Task<IReadOnlyList<TrackingEvent>> ListAsync(
        TrackingNumber trackingNumber,
        CancellationToken cancellationToken
    ) =>
        Task.FromResult<IReadOnlyList<TrackingEvent>>([
            .. _events.Where(e => e.TrackingNumber == trackingNumber).OrderBy(e => e.OccurredAt),
        ]);

    public void Add(TrackingEvent trackingEvent) => _events.Add(trackingEvent);
}
