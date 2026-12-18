using Microsoft.EntityFrameworkCore;
using Waybill.BuildingBlocks.Infrastructure.Persistence;

namespace Waybill.Tracking.Infrastructure.Persistence;

/// <summary>Tracking's database settings, shared by the module, the design-time tools and the seed tools.</summary>
internal static class TrackingDatabase
{
    public static DbContextOptionsBuilder<TrackingDbContext> Configure(
        DbContextOptionsBuilder<TrackingDbContext> options,
        string connectionString
    ) => ModuleDatabase.Configure(options, connectionString, TrackingDbContext.Schema);
}
