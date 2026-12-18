using Microsoft.EntityFrameworkCore;
using Waybill.BuildingBlocks.Infrastructure.Persistence;

namespace Waybill.Billing.Infrastructure.Persistence;

/// <summary>
/// Billing's database settings, shared by the module, the design-time tools and the seed tools.
/// </summary>
internal static class BillingDatabase
{
    public static DbContextOptionsBuilder<BillingDbContext> Configure(
        DbContextOptionsBuilder<BillingDbContext> options,
        string connectionString
    ) => ModuleDatabase.Configure(options, connectionString, BillingDbContext.Schema);
}
