using Waybill.SharedKernel;
using Waybill.Tracking.Application;
using Waybill.Tracking.Domain;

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

    public Task AddAsync(TrackingEvent trackingEvent, CancellationToken cancellationToken)
    {
        _events.Add(trackingEvent);
        return Task.CompletedTask;
    }
}
