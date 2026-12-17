using Waybill.Application.Common;
using Waybill.Domain.Common;
using Waybill.Domain.Delivery;
using Waybill.Domain.Delivery.Events;

namespace Waybill.Application.Delivery;

/// <summary>O9: a courier has collected the parcels of a shipment.</summary>
public sealed class ConfirmPickup(
    IDeliveryJobRepository deliveryJobs,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider
)
{
    public async Task<CommandResult<DeliveryJob>> ExecuteAsync(
        ConfirmPickupCommand command,
        CancellationToken cancellationToken
    )
    {
        var deliveryJob = await deliveryJobs.FindByShipmentAsync(
            command.ShipmentId,
            cancellationToken
        );
        if (deliveryJob is null)
        {
            return DeliveryJobs.NotFound(command.ShipmentId);
        }

        return deliveryJob.ConfirmPickup(command.Courier, timeProvider.GetUtcNow()) switch
        {
            ParcelPickedUp => await SaveAsync(deliveryJob, cancellationToken),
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
