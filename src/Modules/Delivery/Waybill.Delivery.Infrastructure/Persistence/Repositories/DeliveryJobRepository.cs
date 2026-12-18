using Microsoft.EntityFrameworkCore;
using Waybill.Delivery.Application;
using Waybill.Delivery.Domain;
using Waybill.SharedKernel;

namespace Waybill.Delivery.Infrastructure.Persistence.Repositories;

internal sealed class DeliveryJobRepository(DeliveryDbContext dbContext) : IDeliveryJobRepository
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
