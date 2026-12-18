using Waybill.DataGenerator.Rows;
using Waybill.Delivery.Domain;
using Waybill.Delivery.Infrastructure.Persistence.Seeding;

namespace Waybill.DataGenerator.Generation;

/// <summary>
/// Every pickup slot: the history before the first bookable date and the bookable window the
/// application seeds. Reservations count up as the database counts them, so the sequence that picks
/// the courier is the one a booking would have been given.
/// </summary>
public sealed class PickupCalendar
{
    private readonly List<PickupSlotRow> _slots = [];

    private readonly Dictionary<(int Area, DateOnly Date), int> _firstSlotOfDay = [];

    private int[] _reserved = [];

    private PickupCalendar() { }

    public static PickupCalendar Open(
        DataSetRandom random,
        PickupSlotOptions pickupSlots,
        int historyDays
    )
    {
        var calendar = new PickupCalendar();
        var opened = new DateTimeOffset(
            pickupSlots.FirstDate.AddDays(-historyDays).ToDateTime(TimeOnly.MinValue),
            TimeSpan.Zero
        );
        for (var day = -historyDays; day < pickupSlots.Days; day++)
        {
            var date = pickupSlots.FirstDate.AddDays(day);
            for (var area = 1; area <= DeliveryArea.Count; area++)
            {
                calendar._firstSlotOfDay[(area, date)] = calendar._slots.Count;
                foreach (var windowStart in PickupSlot.WindowStarts)
                {
                    calendar._slots.Add(
                        new PickupSlotRow(
                            random.Version7(opened),
                            area,
                            date,
                            windowStart,
                            windowStart.Add(PickupSlot.WindowLength),
                            pickupSlots.Capacity,
                            Reserved: 0
                        )
                    );
                }
            }
        }

        calendar._reserved = new int[calendar._slots.Count];
        return calendar;
    }

    /// <summary>One of the day's windows in the area, chosen at random.</summary>
    public int Pick(DataSetRandom random, DeliveryArea area, DateOnly date) =>
        _firstSlotOfDay[(area.Value, date)] + random.Between(0, PickupSlot.WindowStarts.Count - 1);

    public PickupSlotRow this[int slot] => _slots[slot];

    /// <summary>Reserves a place and returns the reservation's sequence number in the slot.</summary>
    public int Reserve(int slot)
    {
        if (_reserved[slot] == _slots[slot].Capacity)
        {
            throw new InvalidOperationException(
                "The data set books more shipments into a slot than it has places."
            );
        }

        return ++_reserved[slot];
    }

    public void Release(int slot) => _reserved[slot]--;

    public IReadOnlyList<PickupSlotRow> Slots() =>
        [.. _slots.Select((slot, index) => slot with { Reserved = _reserved[index] })];
}
