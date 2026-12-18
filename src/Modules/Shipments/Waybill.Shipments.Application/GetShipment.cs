using Waybill.SharedKernel;
using Waybill.Shipments.Domain;

namespace Waybill.Shipments.Application;

/// <summary>O2: a shipment and its current status; clients poll it after booking.</summary>
public sealed class GetShipment(IShipmentRepository shipments)
{
    public Task<Shipment?> ExecuteAsync(ShipmentId id, CancellationToken cancellationToken) =>
        shipments.FindAsync(id, cancellationToken);
}
