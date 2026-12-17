using Waybill.Application.Notifications;

namespace Waybill.Application.Tests.Fakes;

internal sealed class FakeNotificationProvider : INotificationProvider
{
    public NotificationDelivery NextDelivery { get; set; } = new MessageAccepted("MSG-1");

    public List<NotificationMessage> Sent { get; } = [];

    public Task<NotificationDelivery> SendAsync(
        NotificationMessage message,
        CancellationToken cancellationToken
    )
    {
        Sent.Add(message);
        return Task.FromResult(NextDelivery);
    }
}
