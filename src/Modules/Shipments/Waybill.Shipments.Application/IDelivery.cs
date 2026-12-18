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

    /// <returns>The scheduled pickup, or the reason to reject the shipment.</returns>
    Task<Result<PickupScheduled>> ScheduleAsync(
        SchedulePickup request,
        CancellationToken cancellationToken
    );

    /// <returns>The cancelled pickup, or the reason the shipment can no longer be cancelled.</returns>
    Task<Result<PickupCancelled>> CancelAsync(
        CancelPickup request,
        CancellationToken cancellationToken
    );
}
