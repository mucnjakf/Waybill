using Waybill.Application.Notifications;

namespace Waybill.Notifications.Service.Tests;

internal sealed class FakeNotificationProvider : INotificationProvider
{
    public Task<NotificationDelivery> SendAsync(
        NotificationMessage message,
        CancellationToken cancellationToken
    ) => Task.FromResult<NotificationDelivery>(new MessageAccepted($"MSG-{Guid.NewGuid():N}"));
}
