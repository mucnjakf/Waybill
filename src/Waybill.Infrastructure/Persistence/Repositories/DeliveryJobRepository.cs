using Microsoft.EntityFrameworkCore;
using Waybill.Application.Delivery;
using Waybill.Domain.Delivery;
using Waybill.SharedKernel;

namespace Waybill.Infrastructure.Persistence.Repositories;

internal sealed class DeliveryJobRepository(WaybillDbContext dbContext) : IDeliveryJobRepository
{
    public Task<DeliveryJob?> FindByShipmentAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    ) =>
        dbContext.DeliveryJobs.SingleOrDefaultAsync(
            j => j.ShipmentId == shipmentId,
            cancellationToken
        );

    public void Add(DeliveryJob deliveryJob) => dbContext.DeliveryJobs.Add(deliveryJob);
}
