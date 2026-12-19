using Microsoft.EntityFrameworkCore;
using Waybill.Application.Notifications;
using Waybill.Domain.Common;
using Waybill.Domain.Notifications;

namespace Waybill.Infrastructure.Notifications.Persistence;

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
