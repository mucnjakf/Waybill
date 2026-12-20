using Waybill.Delivery.Contracts;
using Waybill.Delivery.Domain;
using Waybill.SharedKernel;

namespace Waybill.Delivery.Application;

/// <summary>
/// Answers another service's <see cref="RedirectDelivery"/> request. The new delivery area is saved
/// before the answer is sent; a refusal changes nothing. A request that nobody waits for any more is
/// refused.
/// </summary>
public sealed class RedirectDeliveryHandler(
    IDeliveryJobRepository deliveryJobs,
    IDeliveryUnitOfWork unitOfWork,
    TimeProvider timeProvider
)
{
    public const string TooLateReason = "The request to redirect the delivery came too late.";

    public async Task<DeliveryRedirection> HandleAsync(
        RedirectDelivery request,
        CancellationToken cancellationToken
    )
    {
        if (timeProvider.GetUtcNow() > request.ValidUntil)
        {
            return new DeliveryRedirection(request.ShipmentId, TooLateReason);
        }

        var deliveryJob = await deliveryJobs.FindByShipmentAsync(
            request.ShipmentId,
            cancellationToken
        )
            ?? throw new InvalidOperationException(
                $"Confirmed shipment {request.ShipmentId} has no delivery job."
            );

        return deliveryJob.Redirect(DeliveryArea.For(request.DeliveryPostalCode)) switch
        {
            DeliveryArea => await SaveAsync(request, cancellationToken),
            RuleViolation refusal => new DeliveryRedirection(request.ShipmentId, refusal.Reason),
        };
    }

    private async Task<DeliveryRedirection> SaveAsync(
        RedirectDelivery request,
        CancellationToken cancellationToken
    )
    {
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new DeliveryRedirection(request.ShipmentId, RefusalReason: null);
    }
}
