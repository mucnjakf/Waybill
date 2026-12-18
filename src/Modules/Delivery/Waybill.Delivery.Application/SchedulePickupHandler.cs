using Waybill.BuildingBlocks.Application;
using Waybill.Delivery.Contracts;
using Waybill.Delivery.Domain;
using Waybill.SharedKernel;

namespace Waybill.Delivery.Application;

/// <summary>
/// Answers another module's <see cref="SchedulePickup"/> request. The reservation and the delivery job
/// are saved in one transaction before the answer is returned; a full slot changes nothing.
/// </summary>
public sealed class SchedulePickupHandler(
    IPickupSlotRepository pickupSlots,
    PickupScheduler pickupScheduler,
    IDeliveryUnitOfWork unitOfWork
)
{
    public async Task<Result<PickupScheduled>> HandleAsync(
        SchedulePickup request,
        CancellationToken cancellationToken
    )
    {
        var pickupSlot = await pickupSlots.FindAsync(request.PickupSlotId, cancellationToken)
            ?? throw new InvalidOperationException(
                $"Pickup slot {request.PickupSlotId} does not exist."
            );

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        return await pickupScheduler.ScheduleAsync(
            request.ShipmentId,
            request.TrackingNumber,
            pickupSlot,
            cancellationToken
        ) switch
        {
            DeliveryJob => await CommitAsync(transaction, request, cancellationToken),
            RuleViolation refusal => refusal,
        };
    }

    private static async Task<PickupScheduled> CommitAsync(
        IUnitOfWorkTransaction transaction,
        SchedulePickup request,
        CancellationToken cancellationToken
    )
    {
        await transaction.CommitAsync(cancellationToken);
        return new PickupScheduled(request.ShipmentId);
    }
}
