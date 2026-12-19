using Waybill.Domain.Common;
using Waybill.Domain.Notifications;

namespace Waybill.Application.Notifications;

public interface IShipmentContactsRepository
{
    Task<ShipmentContacts?> FindAsync(ShipmentId shipmentId, CancellationToken cancellationToken);

    void Add(ShipmentContacts contacts);
}
