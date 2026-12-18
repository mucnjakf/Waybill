using Waybill.Delivery.Contracts;

namespace Waybill.Delivery.Domain;

/// <summary>
/// A two-hour window in which a courier collects parcels in one area. Reservations are counted
/// atomically in storage, so the capacity holds under concurrent bookings.
/// </summary>
public sealed class PickupSlot
{
    public const int DefaultCapacity = 5_000;

    public static IReadOnlyList<TimeOnly> WindowStarts { get; } =
    [new(8, 0), new(10, 0), new(12, 0), new(14, 0)];

    public static TimeSpan WindowLength { get; } = TimeSpan.FromHours(2);

    private PickupSlot() { }

    public required PickupSlotId Id { get; init; }

    public required DeliveryArea Area { get; init; }

    public required DateOnly Date { get; init; }

    public required TimeOnly WindowStart { get; init; }

    public required TimeOnly WindowEnd { get; init; }

    public required int Capacity { get; init; }

    /// <summary>
    /// Pickups reserved so far. Read-only in the domain: storage maintains it with one atomic update per
    /// reservation, and the persistence mapping loads it through the backing field.
    /// </summary>
    public int Reserved { get; }

    public int Available => Capacity - Reserved;

    public static PickupSlot Open(
        DeliveryArea area,
        DateOnly date,
        TimeOnly windowStart,
        int capacity,
        DateTimeOffset now
    )
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        return new PickupSlot
        {
            Id = PickupSlotId.New(now),
            Area = area,
            Date = date,
            WindowStart = windowStart,
            WindowEnd = windowStart.Add(WindowLength),
            Capacity = capacity,
        };
    }
}
