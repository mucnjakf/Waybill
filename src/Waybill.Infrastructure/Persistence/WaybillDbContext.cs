using Microsoft.EntityFrameworkCore;
using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.Domain.Billing;
using Waybill.Domain.Delivery;
using Waybill.Domain.Notifications;
using Waybill.Domain.Shipments;
using Waybill.Domain.Tracking;

namespace Waybill.Infrastructure.Persistence;

/// <summary>
/// The database context of the contexts not yet extracted into modules: they share one schema and
/// one transaction.
/// </summary>
public sealed class WaybillDbContext(DbContextOptions<WaybillDbContext> options)
    : DbContext(options)
{
    public const string Schema = "waybill";

    public DbSet<Shipment> Shipments => Set<Shipment>();

    public DbSet<Payment> Payments => Set<Payment>();

    public DbSet<DeliveryJob> DeliveryJobs => Set<DeliveryJob>();

    public DbSet<PickupSlot> PickupSlots => Set<PickupSlot>();

    public DbSet<TrackingEvent> TrackingEvents => Set<TrackingEvent>();

    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(WaybillDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        ModelConventions.Apply(configurationBuilder, typeof(Shipment).Assembly);
}
