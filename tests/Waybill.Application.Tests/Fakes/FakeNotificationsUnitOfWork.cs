using Waybill.Notifications.Application;

namespace Waybill.Application.Tests.Fakes;

/// <summary>Records how many times Notifications saved.</summary>
internal sealed class FakeNotificationsUnitOfWork : INotificationsUnitOfWork
{
    public int Saves { get; private set; }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        Saves++;
        return Task.CompletedTask;
    }
}
