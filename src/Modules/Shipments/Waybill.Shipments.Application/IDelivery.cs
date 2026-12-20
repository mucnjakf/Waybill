using Waybill.Delivery.Contracts;
using Waybill.SharedKernel;

namespace Waybill.Shipments.Application;

/// <summary>The Delivery module, as Shipments uses it: through its public contract only.</summary>
public interface IDelivery
{
    /// <returns>The slot, or the reason it cannot be booked.</returns>
    Task<Result<PickupSlotFound>> FindSlotAsync(
        FindPickupSlot request,
        CancellationToken cancellationToken
    );

    /// <returns>The redirected delivery, or the reason the shipment can no longer be redirected.</returns>
    Task<Result<DeliveryRedirected>> RedirectAsync(
        RedirectDelivery request,
        CancellationToken cancellationToken
    );

    /// <returns>The cancelled pickup, or the reason the shipment can no longer be cancelled.</returns>
    Task<Result<PickupCancelled>> CancelAsync(
        CancelPickup request,
        CancellationToken cancellationToken
    );
}
