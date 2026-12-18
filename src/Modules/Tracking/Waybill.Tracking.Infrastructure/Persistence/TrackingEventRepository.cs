using Microsoft.EntityFrameworkCore;
using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.SharedKernel;
using Waybill.Tracking.Application;
using Waybill.Tracking.Domain;

namespace Waybill.Tracking.Infrastructure.Persistence;

internal sealed class TrackingEventRepository(
    TrackingDbContext dbContext,
    InboxUnitOfWork<TrackingDbContext> unitOfWork
) : ITrackingEventRepository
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

    public async Task AddAsync(TrackingEvent trackingEvent, CancellationToken cancellationToken)
    {
        dbContext.TrackingEvents.Add(trackingEvent);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
