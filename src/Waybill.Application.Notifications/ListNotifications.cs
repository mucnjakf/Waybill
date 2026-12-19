using Waybill.Domain.Common;
using Waybill.Domain.Notifications;

namespace Waybill.Application.Notifications;

/// <summary>O11: the notifications sent, or attempted, for a shipment.</summary>
public sealed class ListNotifications(INotificationRepository notifications)
{
    public Task<IReadOnlyList<Notification>> ExecuteAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    ) => notifications.ListByShipmentAsync(shipmentId, cancellationToken);
}
