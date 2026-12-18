using Waybill.Application.Shipments;
using Waybill.Domain.Shipments;
using Waybill.SharedKernel;

namespace Waybill.Infrastructure.Persistence.Repositories;

internal sealed class ShipmentRepository(WaybillDbContext dbContext) : IShipmentRepository
{
    public async Task<Shipment?> FindAsync(ShipmentId id, CancellationToken cancellationToken) =>
        await dbContext.Shipments.FindAsync([id], cancellationToken);

    public void Add(Shipment shipment) => dbContext.Shipments.Add(shipment);
}
