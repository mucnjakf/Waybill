using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Waybill.BuildingBlocks.Infrastructure.Persistence;

/// <summary>
/// The database settings every module shares. The modules of one host use the same PostgreSQL database,
/// the one its connection string <c>waybill</c> names; each owns one schema.
/// </summary>
public static class ModuleDatabase
{
    public const string ConnectionStringName = "waybill";

    public const string MigrationsHistoryTable = "__ef_migrations_history";

    public static string ConnectionString(IConfiguration configuration) =>
        configuration.GetConnectionString(ConnectionStringName)
        ?? throw new InvalidOperationException(
            $"The connection string '{ConnectionStringName}' is not configured."
        );

    /// <param name="options">The options of the module's context.</param>
    /// <param name="connectionString">The database.</param>
    /// <param name="migrationsHistorySchema">
    /// The schema holding the history of the module's migrations: its own, unless it took over a
    /// history kept elsewhere.
    /// </param>
    public static DbContextOptionsBuilder<TContext> Configure<TContext>(
        DbContextOptionsBuilder<TContext> options,
        string connectionString,
        string migrationsHistorySchema
    )
        where TContext : DbContext =>
        options
            .UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable(MigrationsHistoryTable, migrationsHistorySchema)
            )
            .UseSnakeCaseNamingConvention();
}
