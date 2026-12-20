using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Waybill.BuildingBlocks.Infrastructure.Messaging;
using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.Delivery.Application;
using Waybill.Delivery.Contracts;
using Waybill.Delivery.Infrastructure.Persistence;
using Waybill.Delivery.Infrastructure.Persistence.Repositories;
using Waybill.Delivery.Infrastructure.Persistence.Seeding;
using Wolverine;

namespace Waybill.Delivery.Infrastructure;

public static class DeliveryModule
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the Delivery module: its use cases and pickup scheduler, its database context,
        /// repositories and outbox unit of work, the migration of its schema and the seeding of the
        /// pickup slots on start, and the handlers that answer the requests of bookings, cancellations
        /// and redirects.
        /// </summary>
        public IServiceCollection AddDeliveryModule(IConfiguration configuration)
        {
            var connectionString = ModuleDatabase.ConnectionString(configuration);

            services.AddDeliveryApplication();
            services
                .AddOptions<PickupSlotOptions>()
                .BindConfiguration(PickupSlotOptions.Section)
                .ValidateDataAnnotations()
                .Validate(o => o.FirstDate != default, "The first pickup date is not configured.")
                .ValidateOnStart();
            services.AddSingleton(sp => new PickupSlotSeeder(
                sp.GetRequiredService<IOptions<PickupSlotOptions>>().Value,
                sp.GetRequiredService<TimeProvider>()
            ));
            services.AddDbContextPool<DeliveryDbContext>(
                (serviceProvider, options) =>
                    DeliveryDatabase
                        .Configure(
                            (DbContextOptionsBuilder<DeliveryDbContext>)options,
                            connectionString
                        )
                        .UseAsyncSeeding(
                            (dbContext, _, cancellationToken) =>
                                serviceProvider
                                    .GetRequiredService<PickupSlotSeeder>()
                                    .SeedAsync(dbContext, cancellationToken)
                        )
            );
            services.AddHostedService<DatabaseMigrator<DeliveryDbContext>>();
            services.AddHealthChecks().AddDbContextCheck<DeliveryDbContext>();
            services.AddScoped<IDeliveryJobRepository, DeliveryJobRepository>();
            services.AddScoped<IPickupSlotRepository, PickupSlotRepository>();
            services.AddScoped<IDeliveryUnitOfWork, DeliveryUnitOfWork>();

            services.ConfigureWolverine(options =>
            {
                options.AddCommandHandler<SchedulePickupHandler>();
                options.Discovery.IncludeType<CancelPickupHandler>();
                options.Discovery.IncludeType<RedirectDeliveryHandler>();
                options.ListenToService<SchedulePickup>();
                options.SendToService<PickupScheduled>();
                options.SendToService<PickupRefused>();
                options.ListenToService<CancelPickup>();
                options.ListenToService<RedirectDelivery>();
            });
            return services;
        }
    }
}
