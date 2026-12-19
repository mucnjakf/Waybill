using Microsoft.EntityFrameworkCore;
using Waybill.Domain.Common;
using Waybill.Domain.Notifications;
using Waybill.Infrastructure.Persistence.Conversions;

namespace Waybill.Infrastructure.Notifications.Persistence;

/// <summary>
/// The context of the Notifications service's own database.
/// </summary>
public sealed class NotificationsDbContext(DbContextOptions<NotificationsDbContext> options)
    : DbContext(options)
{
    public const string Schema = "notifications";

    public DbSet<Notification> Notifications => Set<Notification>();

    public DbSet<ShipmentContacts> ShipmentContacts => Set<ShipmentContacts>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(NotificationsDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<Enum>().HaveConversion<string>();
        configurationBuilder
            .Properties<NotificationId>()
            .HaveConversion<SingleValueObjectConverter<NotificationId, Guid>>();
        configurationBuilder
            .Properties<ShipmentId>()
            .HaveConversion<SingleValueObjectConverter<ShipmentId, Guid>>();
    }
}
