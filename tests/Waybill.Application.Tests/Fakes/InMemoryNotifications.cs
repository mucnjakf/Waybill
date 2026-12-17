using Waybill.Application.Notifications;
using Waybill.Domain.Common;
using Waybill.Domain.Notifications;

namespace Waybill.Application.Tests.Fakes;

internal sealed class InMemoryNotifications : INotificationRepository
{
    private readonly List<Notification> _notifications = [];

    public IReadOnlyList<Notification> All => _notifications;

    public Task<IReadOnlyList<Notification>> ListByShipmentAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    ) =>
        Task.FromResult<IReadOnlyList<Notification>>([
            .. _notifications.Where(n => n.ShipmentId == shipmentId),
        ]);

    public void Add(Notification notification) => _notifications.Add(notification);
}
