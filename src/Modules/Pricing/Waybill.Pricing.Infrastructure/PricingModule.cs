using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.Pricing.Application;
using Waybill.Pricing.Infrastructure.Persistence;

namespace Waybill.Pricing.Infrastructure;

public static class PricingModule
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the Pricing module: its use cases, its database context and repository, and the
        /// migration of its schema on start.
        /// </summary>
        public IServiceCollection AddPricingModule(IConfiguration configuration)
        {
            var connectionString = ModuleDatabase.ConnectionString(configuration);

            services.AddPricingApplication();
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
            services.AddScoped<ITariffRepository, TariffRepository>();
            return services;
        }
    }
}
