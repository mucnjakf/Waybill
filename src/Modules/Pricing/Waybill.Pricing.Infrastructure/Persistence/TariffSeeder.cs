using Microsoft.EntityFrameworkCore;
using Waybill.Pricing.Domain;

namespace Waybill.Pricing.Infrastructure.Persistence;

/// <summary>
/// Adds the reference tariff table, which every stage starts from, if the table is empty. Runs after
/// the migrations, under their lock, so it can run on every start.
/// </summary>
internal static class TariffSeeder
{
    public static async Task SeedAsync(DbContext context, CancellationToken cancellationToken)
    {
        var dbContext = (PricingDbContext)context;
        if (!await dbContext.Tariffs.AnyAsync(cancellationToken))
        {
            dbContext.Tariffs.AddRange(TariffCatalog.Default());
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
