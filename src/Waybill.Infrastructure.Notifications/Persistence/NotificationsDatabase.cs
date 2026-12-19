using Microsoft.EntityFrameworkCore;

namespace Waybill.Infrastructure.Notifications.Persistence;

/// <summary>The database provider settings, shared by the service and the design-time tools.</summary>
internal static class NotificationsDatabase
{
    public const string ConnectionStringName = "notifications";

    public static DbContextOptionsBuilder<NotificationsDbContext> Configure(
        DbContextOptionsBuilder<NotificationsDbContext> options,
        string connectionString
    ) =>
        options
            .UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable(
                    "__ef_migrations_history",
                    NotificationsDbContext.Schema
                )
            )
            .UseSnakeCaseNamingConvention();
}
