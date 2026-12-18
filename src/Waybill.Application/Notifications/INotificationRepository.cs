using Waybill.Domain.Notifications;
using Waybill.SharedKernel;

namespace Waybill.Application.Notifications;

public interface INotificationRepository
{
    /// <summary>The notifications of a shipment, oldest first.</summary>
    Task<IReadOnlyList<Notification>> ListByShipmentAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    );

    void Add(Notification notification);
}
