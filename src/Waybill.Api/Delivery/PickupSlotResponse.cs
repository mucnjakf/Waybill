using Waybill.Domain.Delivery;

namespace Waybill.Api.Delivery;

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
