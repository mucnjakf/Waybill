namespace Waybill.Notifications.Application;

/// <summary>
/// Saves what Notifications' repositories hold and marks the event being handled as handled, in one
/// transaction.
/// </summary>
public interface INotificationsUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
