using Waybill.BuildingBlocks.Application;
using Waybill.Delivery.Contracts;
using Waybill.Delivery.Domain;
using Waybill.SharedKernel;

namespace Waybill.Delivery.Application;

/// <summary>
/// Decides on another module's <see cref="SchedulePickup"/> request. The reservation and the delivery
/// job are saved in one transaction before the decision is sent; a full slot changes nothing.
/// </summary>
/// <remarks>
/// The request is delivered at least once. A shipment that already has a delivery job keeps the
/// pickup it reserved.
/// </remarks>
public sealed class SchedulePickupHandler(
    IPickupSlotRepository pickupSlots,
    IDeliveryJobRepository deliveryJobs,
    PickupScheduler pickupScheduler,
    IDeliveryUnitOfWork unitOfWork
)
{
    public async Task<IPickupDecision> HandleAsync(
        SchedulePickup request,
        CancellationToken cancellationToken
    ) =>
        await deliveryJobs.FindByShipmentAsync(request.ShipmentId, cancellationToken) is null
            ? await ScheduleAsync(request, cancellationToken)
            : new PickupScheduled(request.ShipmentId);

    private async Task<IPickupDecision> ScheduleAsync(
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
            request.DeliveryPostalCode,
            cancellationToken
        ) switch
        {
            DeliveryJob => await CommitAsync(transaction, request, cancellationToken),
            RuleViolation refusal => new PickupRefused(request.ShipmentId, refusal.Reason),
        };
    }

    private static async Task<IPickupDecision> CommitAsync(
        IUnitOfWorkTransaction transaction,
        SchedulePickup request,
        CancellationToken cancellationToken
    )
    {
        await transaction.CommitAsync(cancellationToken);
        return new PickupScheduled(request.ShipmentId);
    }
}
