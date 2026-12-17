namespace Waybill.DataGenerator.Rows;

public sealed record PickupSlotRow(
    Guid Id,
    int Area,
    DateOnly Date,
    TimeOnly WindowStart,
    TimeOnly WindowEnd,
    int Capacity,
    int Reserved
);
