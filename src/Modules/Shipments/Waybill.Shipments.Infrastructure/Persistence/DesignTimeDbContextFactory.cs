using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Waybill.Shipments.Infrastructure.Persistence;

/// <summary>Lets <c>dotnet ef</c> build the model for migrations; it never connects.</summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ShipmentsDbContext>
{
    public ShipmentsDbContext CreateDbContext(string[] args) =>
        new(
            ShipmentsDatabase
                .Configure(
                    new DbContextOptionsBuilder<ShipmentsDbContext>(),
                    "Host=localhost;Database=shipments;Username=postgres"
                )
                .Options
        );
}
