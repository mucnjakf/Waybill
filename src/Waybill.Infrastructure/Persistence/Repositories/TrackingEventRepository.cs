using Microsoft.EntityFrameworkCore;
using Waybill.Application.Tracking;
using Waybill.Domain.Tracking;
using Waybill.SharedKernel;

namespace Waybill.Infrastructure.Persistence.Repositories;

internal sealed class TrackingEventRepository(WaybillDbContext dbContext) : ITrackingEventRepository
{
    public async Task<IReadOnlyList<TrackingEvent>> ListAsync(
        TrackingNumber trackingNumber,
        CancellationToken cancellationToken
    ) =>
        await dbContext
            .TrackingEvents.AsNoTracking()
            .Where(e => e.TrackingNumber == trackingNumber)
            .OrderBy(e => e.OccurredAt)
            .ThenBy(e => e.Id)
            .ToListAsync(cancellationToken);

    public void Add(TrackingEvent trackingEvent) => dbContext.TrackingEvents.Add(trackingEvent);
}
