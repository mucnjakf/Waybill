using System.ComponentModel.DataAnnotations;
using Waybill.Delivery.Domain;

namespace Waybill.Delivery.Infrastructure.Persistence.Seeding;

/// <summary>
/// The fixed window of pickup dates the database is seeded with. The data set and the workload refer
/// to these slots, so the window is configuration rather than relative to today.
/// </summary>
public sealed class PickupSlotOptions
{
    public const string Section = "Waybill:PickupSlots";

    public DateOnly FirstDate { get; init; }

    [Range(1, 366)]
    public int Days { get; init; }

    [Range(1, int.MaxValue)]
    public int Capacity { get; init; } = PickupSlot.DefaultCapacity;
}
