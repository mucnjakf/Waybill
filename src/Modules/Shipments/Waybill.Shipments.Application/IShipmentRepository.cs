using Waybill.SharedKernel;
using Waybill.Shipments.Domain;

namespace Waybill.Shipments.Application;

public interface IShipmentRepository
{
    Task<Shipment?> FindAsync(ShipmentId id, CancellationToken cancellationToken);

    void Add(Shipment shipment);
}
