using Waybill.Delivery.Application;
using Waybill.Delivery.Contracts;
using Waybill.Delivery.Domain;

namespace Waybill.Application.Tests.Fakes;

/// <summary>Keeps the reservation count beside the slot, as storage does.</summary>
internal sealed class InMemoryPickupSlots : IPickupSlotRepository
{
    private readonly Dictionary<PickupSlotId, PickupSlot> _slots = [];

    private readonly Dictionary<PickupSlotId, int> _reserved = [];

    public int ReservedIn(PickupSlotId id) => _reserved.GetValueOrDefault(id);

    public PickupSlot Add(PickupSlot slot, int reserved = 0)
    {
        _slots.Add(slot.Id, slot);
        _reserved[slot.Id] = reserved;
        return slot;
    }

    public Task<PickupSlot?> FindAsync(PickupSlotId id, CancellationToken cancellationToken) =>
        Task.FromResult(_slots.GetValueOrDefault(id));

    public Task<IReadOnlyList<PickupSlot>> ListAsync(
        DeliveryArea area,
        DateOnly pickupDate,
        CancellationToken cancellationToken
    ) =>
        Task.FromResult<IReadOnlyList<PickupSlot>>([
            .. _slots.Values.Where(s => s.Area == area && s.Date == pickupDate),
        ]);

    public Task<SlotReservation> TryReserveAsync(
        PickupSlotId id,
        CancellationToken cancellationToken
    )
    {
        if (_reserved[id] >= _slots[id].Capacity)
        {
            return Task.FromResult<SlotReservation>(new SlotFull());
        }

        _reserved[id]++;
        return Task.FromResult<SlotReservation>(new SlotReserved(_reserved[id]));
    }

    public Task ReleaseAsync(PickupSlotId id, CancellationToken cancellationToken)
    {
        _reserved[id] = Math.Max(0, _reserved[id] - 1);
        return Task.CompletedTask;
    }
}
