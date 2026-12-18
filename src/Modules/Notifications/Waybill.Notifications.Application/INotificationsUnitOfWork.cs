namespace Waybill.Notifications.Application;

/// <summary>Saves what Notifications' repositories hold, in one transaction.</summary>
public interface INotificationsUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
