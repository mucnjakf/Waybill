namespace Waybill.AcceptanceTests.Contract;

public sealed record PickupSlot(
    Guid Id,
    int Area,
    DateOnly Date,
    TimeOnly WindowStart,
    TimeOnly WindowEnd,
    int Capacity,
    int Available
);
