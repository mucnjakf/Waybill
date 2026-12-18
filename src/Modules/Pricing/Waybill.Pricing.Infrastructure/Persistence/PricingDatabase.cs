using Microsoft.EntityFrameworkCore;
using Waybill.BuildingBlocks.Infrastructure.Persistence;

namespace Waybill.Pricing.Infrastructure.Persistence;

/// <summary>Pricing's database settings, shared by the module, the design-time tools and the seed tools.</summary>
internal static class PricingDatabase
{
    public static DbContextOptionsBuilder<PricingDbContext> Configure(
        DbContextOptionsBuilder<PricingDbContext> options,
        string connectionString
    ) => ModuleDatabase.Configure(options, connectionString, PricingDbContext.Schema);
}
