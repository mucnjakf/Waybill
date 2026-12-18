using Waybill.Notifications.Domain;
using Waybill.SharedKernel;

namespace Waybill.Notifications.Application;

public interface IShipmentContactsRepository
{
    Task<ShipmentContacts?> FindAsync(ShipmentId shipmentId, CancellationToken cancellationToken);

    void Add(ShipmentContacts contacts);
}
