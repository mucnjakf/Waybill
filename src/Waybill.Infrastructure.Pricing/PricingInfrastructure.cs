using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Waybill.Application.Pricing;
using Waybill.Infrastructure.Persistence;
using Waybill.Infrastructure.Pricing.Persistence;

namespace Waybill.Infrastructure.Pricing;

public static class PricingInfrastructure
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers Pricing's database and repository. The database is migrated, and the tariff table
        /// created, when the host starts.
        /// </summary>
        public IServiceCollection AddPricingInfrastructure(IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString(
                PricingDatabase.ConnectionStringName
            )
                ?? throw new InvalidOperationException(
                    $"The connection string '{PricingDatabase.ConnectionStringName}' is not configured."
                );

            services.AddDbContextPool<PricingDbContext>(options =>
                PricingDatabase
                    .Configure((DbContextOptionsBuilder<PricingDbContext>)options, connectionString)
                    .UseAsyncSeeding(
                        (dbContext, _, cancellationToken) =>
                            TariffSeeder.SeedAsync(dbContext, cancellationToken)
                    )
            );
            services.AddHostedService<DatabaseMigrator<PricingDbContext>>();
            services.AddHealthChecks().AddDbContextCheck<PricingDbContext>();
            services.AddOpenTelemetry().WithTracing(tracing => tracing.AddNpgsql());
            services.AddScoped<ITariffRepository, TariffRepository>();
            return services;
        }
    }
}
