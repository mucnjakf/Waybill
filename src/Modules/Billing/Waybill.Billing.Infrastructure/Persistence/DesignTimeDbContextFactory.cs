using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Waybill.Billing.Infrastructure.Persistence;

/// <summary>Lets <c>dotnet ef</c> build the model for migrations; it never connects.</summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<BillingDbContext>
{
    public BillingDbContext CreateDbContext(string[] args) =>
        new(
            BillingDatabase
                .Configure(
                    new DbContextOptionsBuilder<BillingDbContext>(),
                    "Host=localhost;Database=billing;Username=postgres"
                )
                .Options
        );
}
