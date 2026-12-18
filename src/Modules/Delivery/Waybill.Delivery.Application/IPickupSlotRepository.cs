using Waybill.Delivery.Contracts;
using Waybill.Delivery.Domain;

namespace Waybill.Delivery.Application;

/// <summary>
/// Pickup slots and their reservations. Reserving and releasing are single atomic storage
/// operations, so the capacity holds under concurrent bookings without loading the slot.
/// </summary>
public interface IPickupSlotRepository
{
    Task<PickupSlot?> FindAsync(PickupSlotId id, CancellationToken cancellationToken);

    Task<IReadOnlyList<PickupSlot>> ListAsync(
        DeliveryArea area,
        DateOnly pickupDate,
        CancellationToken cancellationToken
    );

    /// <summary>Takes one pickup from the slot's capacity if any is left.</summary>
    Task<SlotReservation> TryReserveAsync(PickupSlotId id, CancellationToken cancellationToken);

    /// <summary>Gives one reserved pickup back to the slot's capacity.</summary>
    Task ReleaseAsync(PickupSlotId id, CancellationToken cancellationToken);
}
