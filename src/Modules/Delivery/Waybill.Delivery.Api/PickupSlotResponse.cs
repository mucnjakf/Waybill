using Waybill.Delivery.Domain;

namespace Waybill.Delivery.Api;

public sealed record PickupSlotResponse(
    Guid Id,
    int Area,
    DateOnly Date,
    TimeOnly WindowStart,
    TimeOnly WindowEnd,
    int Capacity,
    int Available
)
{
    public static PickupSlotResponse From(PickupSlot slot) =>
        new(
            slot.Id.Value,
            slot.Area.Value,
            slot.Date,
            slot.WindowStart,
            slot.WindowEnd,
            slot.Capacity,
            slot.Available
        );
}
