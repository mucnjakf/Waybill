using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Waybill.Application.Common;
using Waybill.Application.Shipments;
using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.Infrastructure.Messaging;
using Waybill.Infrastructure.Modules;
using Waybill.Infrastructure.Persistence;
using Waybill.Infrastructure.Persistence.Repositories;

namespace Waybill.Infrastructure;

public static class InfrastructureServices
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the database, the repositories, the unit of work, the messaging and the requests
        /// to other modules. When the host starts, the database is migrated first, then the messaging
        /// starts.
        /// </summary>
        /// <param name="configuration">The connection string and the options.</param>
        /// <param name="hostAssembly">
        /// The host's assembly, which holds the message handler code generated ahead of time
        /// (<c>Internal/Generated</c>, written by <c>dotnet run -- codegen write</c>).
        /// </param>
        public IServiceCollection AddInfrastructure(
            IConfiguration configuration,
            Assembly hostAssembly
        )
        {
            var connectionString = ModuleDatabase.ConnectionString(configuration);

            services.AddPersistence(connectionString);
            services.AddMessaging(connectionString, hostAssembly);
            return services;
        }

        private void AddPersistence(string connectionString)
        {
            services.AddDbContextPool<WaybillDbContext>(options =>
                WaybillDatabase.Configure(
                    (DbContextOptionsBuilder<WaybillDbContext>)options,
                    connectionString
                )
            );
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new DatabaseTimeProvider()));
            services.AddHostedService<DatabaseMigrator<WaybillDbContext>>();
            services.AddHealthChecks().AddDbContextCheck<WaybillDbContext>();
            services.AddOpenTelemetry().WithTracing(tracing => tracing.AddNpgsql());

            services.AddScoped<IUnitOfWork, EfUnitOfWork>();
            services.AddScoped<IShipmentRepository, ShipmentRepository>();
            services.AddScoped<IPricing, PricingRequests>();
            services.AddScoped<IBilling, BillingRequests>();
            services.AddScoped<IDelivery, DeliveryRequests>();
        }
    }
}
