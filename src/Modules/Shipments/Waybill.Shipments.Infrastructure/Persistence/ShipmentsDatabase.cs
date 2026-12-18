using Microsoft.EntityFrameworkCore;
using Waybill.BuildingBlocks.Infrastructure.Persistence;

namespace Waybill.Shipments.Infrastructure.Persistence;

/// <summary>
/// Shipments' database settings, shared by the module, the design-time tools and the seed tools.
/// </summary>
internal static class ShipmentsDatabase
{
    /// <summary>
    /// The monolith's schema. Shipments is what remained of the monolith, so it keeps the monolith's
    /// migrations, and their history stays where the monolith recorded it: a database of any earlier
    /// version is upgraded by applying the migrations it lacks. Nothing else is left in this schema.
    /// </summary>
    public const string MigrationsHistorySchema = "waybill";

    public static DbContextOptionsBuilder<ShipmentsDbContext> Configure(
        DbContextOptionsBuilder<ShipmentsDbContext> options,
        string connectionString
    ) => ModuleDatabase.Configure(options, connectionString, MigrationsHistorySchema);
}
