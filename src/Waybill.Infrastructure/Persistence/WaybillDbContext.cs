using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Waybill.Domain.Billing;
using Waybill.Domain.Common;
using Waybill.Domain.Delivery;
using Waybill.Domain.Notifications;
using Waybill.Domain.Pricing;
using Waybill.Domain.Shipments;
using Waybill.Domain.Tracking;
using Waybill.Infrastructure.Persistence.Conversions;

namespace Waybill.Infrastructure.Persistence;

/// <summary>
/// The monolith's single database context: all six contexts share one schema and one transaction.
/// </summary>
public sealed class WaybillDbContext(DbContextOptions<WaybillDbContext> options)
    : DbContext(options)
{
    public const string Schema = "waybill";

    /// <summary>Where the value objects are found that the conventions map.</summary>
    private static readonly Assembly[] DomainAssemblies =
    [
        typeof(ShipmentId).Assembly,
        typeof(Shipment).Assembly,
        typeof(Notification).Assembly,
    ];

    public DbSet<Shipment> Shipments => Set<Shipment>();

    public DbSet<Payment> Payments => Set<Payment>();

    public DbSet<DeliveryJob> DeliveryJobs => Set<DeliveryJob>();

    public DbSet<PickupSlot> PickupSlots => Set<PickupSlot>();

    public DbSet<Tariff> Tariffs => Set<Tariff>();

    public DbSet<TrackingEvent> TrackingEvents => Set<TrackingEvent>();

    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(WaybillDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<Enum>().HaveConversion<string>();
        foreach (var valueObject in DomainAssemblies.SelectMany(SingleValueObjectType.In))
        {
            configurationBuilder
                .Properties(valueObject.Type)
                .HaveConversion(valueObject.ConverterType);
        }
    }
}
