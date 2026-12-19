using Waybill.Notifications.Application;

namespace Waybill.Services.Tests.Notifications;

internal sealed class FakeNotificationProvider : INotificationProvider
{
    public Task<NotificationDelivery> SendAsync(
        NotificationMessage message,
        CancellationToken cancellationToken
    ) => Task.FromResult<NotificationDelivery>(new MessageAccepted($"MSG-{Guid.NewGuid():N}"));
}
