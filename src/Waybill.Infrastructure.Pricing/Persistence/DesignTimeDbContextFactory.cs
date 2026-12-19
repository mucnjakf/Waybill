using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Waybill.Infrastructure.Pricing.Persistence;

/// <summary>Lets <c>dotnet ef</c> build the model for migrations; it never connects.</summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<PricingDbContext>
{
    public PricingDbContext CreateDbContext(string[] args) =>
        new(
            PricingDatabase
                .Configure(
                    new DbContextOptionsBuilder<PricingDbContext>(),
                    "Host=localhost;Database=pricing;Username=postgres"
                )
                .Options
        );
}
