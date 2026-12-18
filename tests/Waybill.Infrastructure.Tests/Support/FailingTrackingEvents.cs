using Waybill.SharedKernel;
using Waybill.Tracking.Application;
using Waybill.Tracking.Domain;

namespace Waybill.Infrastructure.Tests.Support;

/// <summary>A tracking store that is down: every call fails.</summary>
internal sealed class FailingTrackingEvents : ITrackingEventRepository
{
    public Task<IReadOnlyList<TrackingEvent>> ListAsync(
        TrackingNumber trackingNumber,
        CancellationToken cancellationToken
    ) => throw new InvalidOperationException("The tracking store is down.");

    public Task AddAsync(TrackingEvent trackingEvent, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("The tracking store is down.");
}
