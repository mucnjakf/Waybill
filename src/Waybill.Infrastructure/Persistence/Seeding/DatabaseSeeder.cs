using Microsoft.EntityFrameworkCore;
using Waybill.Domain.Delivery;

namespace Waybill.Infrastructure.Persistence.Seeding;

/// <summary>
/// Adds the reference data every stage starts from that is still in this schema: the pickup slots of
/// the configured window. Runs after the migrations and is idempotent, so it can run on every start.
/// </summary>
internal sealed class DatabaseSeeder(PickupSlotOptions pickupSlots, TimeProvider timeProvider)
{
    public async Task SeedAsync(DbContext context, CancellationToken cancellationToken)
    {
        var dbContext = (WaybillDbContext)context;
        await SeedPickupSlotsAsync(dbContext, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedPickupSlotsAsync(
        WaybillDbContext dbContext,
        CancellationToken cancellationToken
    )
    {
        var lastDate = pickupSlots.FirstDate.AddDays(pickupSlots.Days - 1);
        var existing = (
            await dbContext
                .PickupSlots.Where(s => s.Date >= pickupSlots.FirstDate && s.Date <= lastDate)
                .Select(s => new
                {
                    s.Area,
                    s.Date,
                    s.WindowStart,
                })
                .ToListAsync(cancellationToken)
        )
            .Select(s => (s.Area.Value, s.Date, s.WindowStart))
            .ToHashSet();

        var now = timeProvider.GetUtcNow();
        for (var day = 0; day < pickupSlots.Days; day++)
        {
            var date = pickupSlots.FirstDate.AddDays(day);
            for (var area = 1; area <= DeliveryArea.Count; area++)
            {
                foreach (var windowStart in PickupSlot.WindowStarts)
                {
                    if (!existing.Contains((area, date, windowStart)))
                    {
                        dbContext.PickupSlots.Add(
                            PickupSlot.Open(
                                DeliveryArea.From(area),
                                date,
                                windowStart,
                                pickupSlots.Capacity,
                                now
                            )
                        );
                    }
                }
            }
        }
    }
}
