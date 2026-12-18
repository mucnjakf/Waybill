using Microsoft.EntityFrameworkCore;
using Waybill.Notifications.Application;
using Waybill.Notifications.Domain;
using Waybill.SharedKernel;

namespace Waybill.Notifications.Infrastructure.Persistence;

internal sealed class NotificationRepository(NotificationsDbContext dbContext)
    : INotificationRepository
{
    public async Task<IReadOnlyList<Notification>> ListByShipmentAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    ) =>
        await dbContext
            .Notifications.AsNoTracking()
            .Where(n => n.ShipmentId == shipmentId)
            .OrderBy(n => n.CreatedAt)
            .ThenBy(n => n.Id)
            .ToListAsync(cancellationToken);

    public void Add(Notification notification) => dbContext.Notifications.Add(notification);
}
