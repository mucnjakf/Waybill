using Microsoft.EntityFrameworkCore;
using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.Delivery.Contracts;
using Waybill.Shipments.Application;
using Waybill.Shipments.Domain;

namespace Waybill.Shipments.Infrastructure.Persistence;

/// <summary>
/// Shipments' database context; it owns the <c>shipments</c> schema and nothing else.
/// </summary>
public sealed class ShipmentsDbContext(DbContextOptions<ShipmentsDbContext> options)
    : DbContext(options)
{
    public const string Schema = "shipments";

    public DbSet<Shipment> Shipments => Set<Shipment>();

    public DbSet<BookingSaga> BookingSagas => Set<BookingSaga>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ShipmentsDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        ModelConventions.Apply(
            configurationBuilder,
            typeof(Shipment).Assembly,
            typeof(PickupSlotId).Assembly
        );
}
