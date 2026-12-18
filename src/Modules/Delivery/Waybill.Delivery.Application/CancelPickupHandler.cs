using Waybill.BuildingBlocks.Application;
using Waybill.Delivery.Contracts;
using Waybill.Delivery.Domain;
using Waybill.SharedKernel;

namespace Waybill.Delivery.Application;

/// <summary>
/// Answers another module's <see cref="CancelPickup"/> request. The cancelled delivery job and the
/// pickup given back to the slot are saved in one transaction before the answer is returned; a
/// refusal changes nothing, and neither does repeating the request.
/// </summary>
public sealed class CancelPickupHandler(
    PickupScheduler pickupScheduler,
    IDeliveryUnitOfWork unitOfWork
)
{
    public async Task<Result<PickupCancelled>> HandleAsync(
        CancelPickup request,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        return await pickupScheduler.CancelAsync(request.ShipmentId, cancellationToken) switch
        {
            DeliveryJob => await CommitAsync(transaction, request, cancellationToken),
            RuleViolation refusal => refusal,
        };
    }

    private static async Task<PickupCancelled> CommitAsync(
        IUnitOfWorkTransaction transaction,
        CancelPickup request,
        CancellationToken cancellationToken
    )
    {
        await transaction.CommitAsync(cancellationToken);
        return new PickupCancelled(request.ShipmentId);
    }
}
