using Waybill.Notifications.Application;

namespace Waybill.Notifications.Infrastructure.Persistence;

internal sealed class NotificationsUnitOfWork(NotificationsDbContext dbContext)
    : INotificationsUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
