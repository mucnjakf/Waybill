using Microsoft.EntityFrameworkCore;
using Waybill.Billing.Domain;
using Waybill.BuildingBlocks.Infrastructure.Persistence;

namespace Waybill.Billing.Infrastructure.Persistence;

/// <summary>Billing's database context; it owns the <c>billing</c> schema and nothing else.</summary>
public sealed class BillingDbContext(DbContextOptions<BillingDbContext> options)
    : DbContext(options)
{
    public const string Schema = "billing";

    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BillingDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        ModelConventions.Apply(configurationBuilder, typeof(Payment).Assembly);
}
