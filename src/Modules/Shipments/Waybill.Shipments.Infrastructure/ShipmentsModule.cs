using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Waybill.BuildingBlocks.Infrastructure.Messaging;
using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.Shipments.Application;
using Waybill.Shipments.Infrastructure.Modules;
using Waybill.Shipments.Infrastructure.Persistence;
using Waybill.Shipments.Infrastructure.Persistence.Repositories;
using Wolverine;

namespace Waybill.Shipments.Infrastructure;

public static class ShipmentsModule
{
    /// <summary>
    /// The queue on which Shipments receives the integration events that move its shipments along.
    /// </summary>
    public static EventConsumer EventConsumer { get; } = new("shipments", typeof(ShipmentProgress));

    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the Shipments module: its use cases, its database context, repository and outbox
        /// unit of work, the migration of its schema on start, its requests to other modules, and its
        /// consumer of other modules' integration events.
        /// </summary>
        public IServiceCollection AddShipmentsModule(IConfiguration configuration)
        {
            var connectionString = ModuleDatabase.ConnectionString(configuration);

            services.AddShipmentsApplication();
            services.AddDbContextPool<ShipmentsDbContext>(options =>
                ShipmentsDatabase.Configure(
                    (DbContextOptionsBuilder<ShipmentsDbContext>)options,
                    connectionString
                )
            );
            services.AddHostedService<DatabaseMigrator<ShipmentsDbContext>>();
            services.AddHealthChecks().AddDbContextCheck<ShipmentsDbContext>();
            services.AddScoped<IShipmentRepository, ShipmentRepository>();
            services.AddScoped<IShipmentsUnitOfWork, ShipmentsUnitOfWork>();
            services.AddScoped<IPricing, PricingRequests>();
            services.AddScoped<IBilling, BillingRequests>();
            services.AddScoped<IDelivery, DeliveryRequests>();
            services.ConfigureWolverine(options => options.AddEventConsumer(EventConsumer));
            return services;
        }
    }
}
