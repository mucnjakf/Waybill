using Waybill.SharedKernel;
using Waybill.Shipments.Application;
using Waybill.Shipments.Domain;

namespace Waybill.Shipments.Infrastructure.Persistence.Repositories;

internal sealed class ShipmentRepository(ShipmentsDbContext dbContext) : IShipmentRepository
{
    public async Task<Shipment?> FindAsync(ShipmentId id, CancellationToken cancellationToken) =>
        await dbContext.Shipments.FindAsync([id], cancellationToken);

    public void Add(Shipment shipment) => dbContext.Shipments.Add(shipment);
}
