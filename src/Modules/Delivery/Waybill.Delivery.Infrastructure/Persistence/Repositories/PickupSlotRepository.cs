using Microsoft.EntityFrameworkCore;
using Waybill.Delivery.Application;
using Waybill.Delivery.Contracts;
using Waybill.Delivery.Domain;

namespace Waybill.Delivery.Infrastructure.Persistence.Repositories;

/// <summary>
/// Reads pickup slots without tracking them and changes their reservation count only through single
/// conditional updates, so concurrent bookings can never exceed the capacity.
/// </summary>
internal sealed class PickupSlotRepository(DeliveryDbContext dbContext) : IPickupSlotRepository
{
    public Task<PickupSlot?> FindAsync(PickupSlotId id, CancellationToken cancellationToken) =>
        dbContext
            .PickupSlots.AsNoTracking()
            .SingleOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task<IReadOnlyList<PickupSlot>> ListAsync(
        DeliveryArea area,
        DateOnly pickupDate,
        CancellationToken cancellationToken
    ) =>
        await dbContext
            .PickupSlots.AsNoTracking()
            .Where(s => s.Area == area && s.Date == pickupDate)
            .OrderBy(s => s.WindowStart)
            .ToListAsync(cancellationToken);

    public async Task<SlotReservation> TryReserveAsync(
        PickupSlotId id,
        CancellationToken cancellationToken
    )
    {
        // Not composable: EF would wrap a composed query in a subselect, which an UPDATE cannot be.
        var reserved = await dbContext
            .Database.SqlQuery<int>(
                $"""
                UPDATE delivery.pickup_slots
                SET reserved = reserved + 1
                WHERE id = {id.Value} AND reserved < capacity
                RETURNING reserved AS "Value"
                """
            )
            .ToListAsync(cancellationToken);

        return reserved is [var sequence] ? new SlotReserved(sequence) : new SlotFull();
    }

    public async Task ReleaseAsync(PickupSlotId id, CancellationToken cancellationToken) =>
        await dbContext.Database.ExecuteSqlAsync(
            $"""
            UPDATE delivery.pickup_slots
            SET reserved = reserved - 1
            WHERE id = {id.Value} AND reserved > 0
            """,
            cancellationToken
        );
}
