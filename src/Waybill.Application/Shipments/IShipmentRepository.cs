using Waybill.Domain.Shipments;
using Waybill.SharedKernel;

namespace Waybill.Application.Shipments;

public interface IShipmentRepository
{
    Task<Shipment?> FindAsync(ShipmentId id, CancellationToken cancellationToken);

    void Add(Shipment shipment);
}
