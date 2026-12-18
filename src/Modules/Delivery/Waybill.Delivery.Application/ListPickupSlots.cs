using Waybill.Delivery.Domain;
using Waybill.SharedKernel;

namespace Waybill.Delivery.Application;

/// <summary>O8: the pickup slots on a date in the delivery area that serves a postal code.</summary>
public sealed class ListPickupSlots(IPickupSlotRepository pickupSlots)
{
    public Task<IReadOnlyList<PickupSlot>> ExecuteAsync(
        PostalCode postalCode,
        DateOnly pickupDate,
        CancellationToken cancellationToken
    ) => pickupSlots.ListAsync(DeliveryArea.For(postalCode), pickupDate, cancellationToken);
}
