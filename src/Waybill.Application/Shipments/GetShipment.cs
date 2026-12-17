using Waybill.Domain.Common;
using Waybill.Domain.Shipments;

namespace Waybill.Application.Shipments;

/// <summary>O2: a shipment and its current status; clients poll it after booking.</summary>
public sealed class GetShipment(IShipmentRepository shipments)
{
    public Task<Shipment?> ExecuteAsync(ShipmentId id, CancellationToken cancellationToken) =>
        shipments.FindAsync(id, cancellationToken);
}
