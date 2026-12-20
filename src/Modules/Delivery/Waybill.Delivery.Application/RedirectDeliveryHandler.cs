using Waybill.Delivery.Contracts;
using Waybill.Delivery.Domain;
using Waybill.SharedKernel;

namespace Waybill.Delivery.Application;

/// <summary>
/// Answers another module's <see cref="RedirectDelivery"/> request. The new delivery area is saved
/// before the answer is returned; a refusal changes nothing.
/// </summary>
public sealed class RedirectDeliveryHandler(
    IDeliveryJobRepository deliveryJobs,
    IDeliveryUnitOfWork unitOfWork
)
{
    public async Task<Result<DeliveryRedirected>> HandleAsync(
        RedirectDelivery request,
        CancellationToken cancellationToken
    )
    {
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
            RuleViolation refusal => refusal,
        };
    }

    private async Task<DeliveryRedirected> SaveAsync(
        RedirectDelivery request,
        CancellationToken cancellationToken
    )
    {
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new DeliveryRedirected(request.ShipmentId);
    }
}
