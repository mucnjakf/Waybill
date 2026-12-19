using Microsoft.EntityFrameworkCore;
using Waybill.Pricing.Domain;
using Waybill.Pricing.Infrastructure.Persistence;

namespace Waybill.DataGenerator.Loading;

/// <summary>The Pricing service's database: the reference tariff table, the same for every data set.</summary>
internal static class SeedPricingDatabase
{
    public const string ConnectionStringName = "pricing";

    public static async Task SeedAsync(string connectionString, CancellationToken cancellationToken)
    {
        await using var pricing = new PricingDbContext(
            PricingDatabase
                .Configure(new DbContextOptionsBuilder<PricingDbContext>(), connectionString)
                .Options
        );
        await ServiceDatabase.SeedAsync(
            pricing,
            pricing.Tariffs,
            async _ =>
            {
                pricing.Tariffs.AddRange(TariffCatalog.Default());
                await pricing.SaveChangesAsync(cancellationToken);
            },
            cancellationToken
        );
    }
}
