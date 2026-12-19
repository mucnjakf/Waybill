using Microsoft.EntityFrameworkCore;

namespace Waybill.Infrastructure.Pricing.Persistence;

/// <summary>The database provider settings, shared by the service and the design-time tools.</summary>
internal static class PricingDatabase
{
    public const string ConnectionStringName = "pricing";

    public static DbContextOptionsBuilder<PricingDbContext> Configure(
        DbContextOptionsBuilder<PricingDbContext> options,
        string connectionString
    ) =>
        options
            .UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", PricingDbContext.Schema)
            )
            .UseSnakeCaseNamingConvention();
}
