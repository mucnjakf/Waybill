using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Waybill.BuildingBlocks.Infrastructure.Persistence;

/// <summary>
/// The database settings every module shares. All modules use the same PostgreSQL database; each
/// owns one schema, which also holds the history of its migrations.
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

    public static DbContextOptionsBuilder<TContext> Configure<TContext>(
        DbContextOptionsBuilder<TContext> options,
        string connectionString,
        string schema
    )
        where TContext : DbContext =>
        options
            .UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable(MigrationsHistoryTable, schema)
            )
            .UseSnakeCaseNamingConvention();
}
