using Waybill.Application.Common;
using Waybill.Domain.Common;
using Waybill.Domain.Delivery;
using Waybill.Domain.Delivery.Events;

namespace Waybill.Application.Delivery;

/// <summary>F3: the recipient collects the parcels of a shipment from a locker.</summary>
public sealed class CollectParcels(
    IDeliveryJobRepository deliveryJobs,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider
)
{
    public async Task<CommandResult<DeliveryJob>> ExecuteAsync(
        ShipmentId shipmentId,
        PickupCode pickupCode,
        CancellationToken cancellationToken
    )
    {
        var deliveryJob = await deliveryJobs.FindByShipmentAsync(shipmentId, cancellationToken);
        if (deliveryJob is null)
        {
            return DeliveryJobs.NotFound(shipmentId);
        }

        return deliveryJob.Collect(pickupCode, timeProvider.GetUtcNow()) switch
        {
            ParcelCollected => await SaveAsync(deliveryJob, cancellationToken),
            RuleViolation violation => violation,
        };
    }

    private async Task<DeliveryJob> SaveAsync(
        DeliveryJob deliveryJob,
        CancellationToken cancellationToken
    )
    {
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return deliveryJob;
    }
}
