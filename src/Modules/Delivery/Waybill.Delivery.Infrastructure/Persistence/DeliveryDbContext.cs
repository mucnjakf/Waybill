using Microsoft.EntityFrameworkCore;
using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.Delivery.Contracts;
using Waybill.Delivery.Domain;

namespace Waybill.Delivery.Infrastructure.Persistence;

/// <summary>Delivery's database context; it owns the <c>delivery</c> schema and nothing else.</summary>
public sealed class DeliveryDbContext(DbContextOptions<DeliveryDbContext> options)
    : DbContext(options)
{
    public const string Schema = "delivery";

    public DbSet<DeliveryJob> DeliveryJobs => Set<DeliveryJob>();

    public DbSet<PickupSlot> PickupSlots => Set<PickupSlot>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DeliveryDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        ModelConventions.Apply(
            configurationBuilder,
            typeof(DeliveryJob).Assembly,
            typeof(PickupSlotId).Assembly
        );
}
