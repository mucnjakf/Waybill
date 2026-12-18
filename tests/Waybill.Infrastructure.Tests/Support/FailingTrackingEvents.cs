using Waybill.Application.Tracking;
using Waybill.Domain.Tracking;
using Waybill.SharedKernel;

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
