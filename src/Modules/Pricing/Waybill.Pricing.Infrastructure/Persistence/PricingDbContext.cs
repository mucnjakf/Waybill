using Microsoft.EntityFrameworkCore;
using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.Pricing.Domain;

namespace Waybill.Pricing.Infrastructure.Persistence;

/// <summary>Pricing's database context; it owns the <c>pricing</c> schema and nothing else.</summary>
public sealed class PricingDbContext(DbContextOptions<PricingDbContext> options)
    : DbContext(options)
{
    public const string Schema = "pricing";

    public DbSet<Tariff> Tariffs => Set<Tariff>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PricingDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        ModelConventions.Apply(configurationBuilder, typeof(Tariff).Assembly);
}
