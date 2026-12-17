using Waybill.Application.Notifications;

namespace Waybill.Infrastructure.Tests.Support;

internal sealed class FakeNotificationProvider : INotificationProvider
{
    public Task<NotificationDelivery> SendAsync(
        NotificationMessage message,
        CancellationToken cancellationToken
    ) => Task.FromResult<NotificationDelivery>(new MessageAccepted($"MSG-{Guid.NewGuid():N}"));
}
