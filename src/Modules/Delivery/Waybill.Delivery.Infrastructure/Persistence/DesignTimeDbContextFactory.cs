using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Waybill.Delivery.Infrastructure.Persistence;

/// <summary>Lets <c>dotnet ef</c> build the model for migrations; it never connects.</summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<DeliveryDbContext>
{
    public DeliveryDbContext CreateDbContext(string[] args) =>
        new(
            DeliveryDatabase
                .Configure(
                    new DbContextOptionsBuilder<DeliveryDbContext>(),
                    "Host=localhost;Database=delivery;Username=postgres"
                )
                .Options
        );
}
