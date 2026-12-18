using Microsoft.EntityFrameworkCore;
using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.Tracking.Domain;

namespace Waybill.Tracking.Infrastructure.Persistence;

/// <summary>Tracking's database context; it owns the <c>tracking</c> schema and nothing else.</summary>
public sealed class TrackingDbContext(DbContextOptions<TrackingDbContext> options)
    : DbContext(options)
{
    public const string Schema = "tracking";

    public DbSet<TrackingEvent> TrackingEvents => Set<TrackingEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TrackingDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        ModelConventions.Apply(configurationBuilder, typeof(TrackingEvent).Assembly);
}
