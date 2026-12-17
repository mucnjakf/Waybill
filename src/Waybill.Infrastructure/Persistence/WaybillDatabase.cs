using Microsoft.EntityFrameworkCore;

namespace Waybill.Infrastructure.Persistence;

/// <summary>The database provider settings, shared by the application and the design-time tools.</summary>
internal static class WaybillDatabase
{
    public const string ConnectionStringName = "waybill";

    public static DbContextOptionsBuilder<WaybillDbContext> Configure(
        DbContextOptionsBuilder<WaybillDbContext> options,
        string connectionString
    ) =>
        options
            .UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", WaybillDbContext.Schema)
            )
            .UseSnakeCaseNamingConvention();
}
