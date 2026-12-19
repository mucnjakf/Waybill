using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Waybill.Infrastructure.Pricing;
using Waybill.Infrastructure.Pricing.Persistence;

namespace Waybill.DataGenerator.Loading;

/// <summary>
/// Creates the seed state of the Pricing service's database, its schema and the tariff table, the way
/// the service does when it starts, then fresh planner statistics.
/// </summary>
internal static class SeedPricingDatabase
{
    public const string ConnectionStringName = "pricing";

    public static async Task SeedAsync(string connectionString, CancellationToken cancellationToken)
    {
        var builder = Host.CreateEmptyApplicationBuilder(settings: null);
        builder.Configuration.AddInMemoryCollection([
            new($"ConnectionStrings:{ConnectionStringName}", connectionString),
        ]);
        builder.Services.AddPricingInfrastructure(builder.Configuration);
        using var host = builder.Build();
        await host.StartAsync(cancellationToken);

        await using (var scope = host.Services.CreateAsyncScope())
        {
            await scope
                .ServiceProvider.GetRequiredService<PricingDbContext>()
                .Database.ExecuteSqlRawAsync("VACUUM (ANALYZE)", cancellationToken);
        }

        await host.StopAsync(cancellationToken);
    }
}
