using Waybill.BuildingBlocks.Application;
using Waybill.Delivery.Contracts;
using Waybill.Delivery.Domain;
using Waybill.SharedKernel;

namespace Waybill.Delivery.Application;

/// <summary>
/// Answers another service's <see cref="CancelPickup"/> request. The cancelled delivery job and the
/// pickup given back to the slot are saved in one transaction before the answer is sent; a
/// refusal changes nothing, and neither does repeating the request. A request that nobody waits for
/// any more is refused.
/// </summary>
public sealed class CancelPickupHandler(
    PickupScheduler pickupScheduler,
    IDeliveryUnitOfWork unitOfWork,
    TimeProvider timeProvider
)
{
    public const string TooLateReason = "The request to cancel the pickup came too late.";

    public async Task<PickupCancellation> HandleAsync(
        CancelPickup request,
        CancellationToken cancellationToken
    )
    {
        if (timeProvider.GetUtcNow() > request.ValidUntil)
        {
            return new PickupCancellation(request.ShipmentId, TooLateReason);
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        return await pickupScheduler.CancelAsync(request.ShipmentId, cancellationToken) switch
        {
            DeliveryJob => await CommitAsync(transaction, request, cancellationToken),
            RuleViolation refusal => new PickupCancellation(request.ShipmentId, refusal.Reason),
        };
    }

    private static async Task<PickupCancellation> CommitAsync(
        IUnitOfWorkTransaction transaction,
        CancelPickup request,
        CancellationToken cancellationToken
    )
    {
        await transaction.CommitAsync(cancellationToken);
        return new PickupCancellation(request.ShipmentId, RefusalReason: null);
    }
}
