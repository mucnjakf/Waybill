using Microsoft.EntityFrameworkCore;
using Waybill.BuildingBlocks.Infrastructure.Persistence;

namespace Waybill.Delivery.Infrastructure.Persistence;

/// <summary>
/// Delivery's database settings, shared by the module, the design-time tools and the seed tools.
/// </summary>
internal static class DeliveryDatabase
{
    public static DbContextOptionsBuilder<DeliveryDbContext> Configure(
        DbContextOptionsBuilder<DeliveryDbContext> options,
        string connectionString
    ) => ModuleDatabase.Configure(options, connectionString, DeliveryDbContext.Schema);
}
