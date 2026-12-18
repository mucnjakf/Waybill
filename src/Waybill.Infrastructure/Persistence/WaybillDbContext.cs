using Microsoft.EntityFrameworkCore;
using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.Domain.Shipments;

namespace Waybill.Infrastructure.Persistence;

/// <summary>
/// The database context of Shipments, the context not yet extracted into a module; it owns the
/// <c>waybill</c> schema.
/// </summary>
public sealed class WaybillDbContext(DbContextOptions<WaybillDbContext> options)
    : DbContext(options)
{
    public const string Schema = "waybill";

    public DbSet<Shipment> Shipments => Set<Shipment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(WaybillDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        ModelConventions.Apply(configurationBuilder, typeof(Shipment).Assembly);
}
