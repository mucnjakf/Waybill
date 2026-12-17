using Waybill.Application.Tracking;
using Waybill.Domain.Common;
using Waybill.Domain.Tracking;

namespace Waybill.Infrastructure.Tests.Support;

/// <summary>A tracking store that is down: every call fails.</summary>
internal sealed class FailingTrackingEvents : ITrackingEventRepository
{
    public Task<IReadOnlyList<TrackingEvent>> ListAsync(
        TrackingNumber trackingNumber,
        CancellationToken cancellationToken
    ) => throw new InvalidOperationException("The tracking store is down.");

    public void Add(TrackingEvent trackingEvent) =>
        throw new InvalidOperationException("The tracking store is down.");
}
