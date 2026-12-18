using Microsoft.EntityFrameworkCore;
using Waybill.BuildingBlocks.Infrastructure.Persistence;

namespace Waybill.Infrastructure.Persistence;

/// <summary>The database provider settings, shared by the application and the design-time tools.</summary>
internal static class WaybillDatabase
{
    public static DbContextOptionsBuilder<WaybillDbContext> Configure(
        DbContextOptionsBuilder<WaybillDbContext> options,
        string connectionString
    ) => ModuleDatabase.Configure(options, connectionString, WaybillDbContext.Schema);
}
