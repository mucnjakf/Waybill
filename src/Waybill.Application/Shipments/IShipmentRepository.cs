using Waybill.Domain.Common;
using Waybill.Domain.Shipments;

namespace Waybill.Application.Shipments;

public interface IShipmentRepository
{
    Task<Shipment?> FindAsync(ShipmentId id, CancellationToken cancellationToken);

    void Add(Shipment shipment);
}
