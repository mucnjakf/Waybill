using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Waybill.Infrastructure.Persistence;

/// <summary>Lets <c>dotnet ef</c> build the model for migrations; it never connects.</summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<WaybillDbContext>
{
    public WaybillDbContext CreateDbContext(string[] args) =>
        new(
            WaybillDatabase
                .Configure(
                    new DbContextOptionsBuilder<WaybillDbContext>(),
                    "Host=localhost;Database=waybill;Username=postgres"
                )
                .Options
        );
}
