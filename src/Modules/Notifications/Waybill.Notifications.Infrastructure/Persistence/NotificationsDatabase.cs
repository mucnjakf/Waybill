using Microsoft.EntityFrameworkCore;
using Waybill.BuildingBlocks.Infrastructure.Persistence;

namespace Waybill.Notifications.Infrastructure.Persistence;

/// <summary>
/// Notifications' database settings, shared by the module, the design-time tools and the seed tools.
/// </summary>
internal static class NotificationsDatabase
{
    public static DbContextOptionsBuilder<NotificationsDbContext> Configure(
        DbContextOptionsBuilder<NotificationsDbContext> options,
        string connectionString
    ) => ModuleDatabase.Configure(options, connectionString, NotificationsDbContext.Schema);
}
