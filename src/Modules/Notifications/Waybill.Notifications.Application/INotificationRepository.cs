using Waybill.Notifications.Domain;
using Waybill.SharedKernel;

namespace Waybill.Notifications.Application;

public interface INotificationRepository
{
    /// <summary>The notifications of a shipment, oldest first.</summary>
    Task<IReadOnlyList<Notification>> ListByShipmentAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    );

    void Add(Notification notification);
}
