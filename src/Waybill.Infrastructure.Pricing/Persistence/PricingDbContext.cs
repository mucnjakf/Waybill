using Microsoft.EntityFrameworkCore;
using Waybill.Domain.Pricing;
using Waybill.Infrastructure.Persistence.Conversions;

namespace Waybill.Infrastructure.Pricing.Persistence;

/// <summary>The context of the Pricing service's own database.</summary>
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

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<Enum>().HaveConversion<string>();
        configurationBuilder
            .Properties<TariffId>()
            .HaveConversion<SingleValueObjectConverter<TariffId, int>>();
    }
}
