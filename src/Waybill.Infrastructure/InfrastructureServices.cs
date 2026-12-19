using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Npgsql;
using Waybill.Application.Billing;
using Waybill.Application.Common;
using Waybill.Application.Delivery;
using Waybill.Application.Notifications;
using Waybill.Application.Pricing;
using Waybill.Application.Shipments;
using Waybill.Application.Tracking;
using Waybill.Infrastructure.Persistence;
using Waybill.Infrastructure.Persistence.Repositories;
using Waybill.Infrastructure.Persistence.Seeding;
using Waybill.Infrastructure.Providers;
using Waybill.Infrastructure.Providers.Notifications;
using Waybill.Infrastructure.Providers.Payments;
using Waybill.Infrastructure.Providers.Pricing;

namespace Waybill.Infrastructure;

public static class InfrastructureServices
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the database, the repositories, the unit of work and the provider clients. The
        /// database is migrated and seeded when the host starts.
        /// </summary>
        public IServiceCollection AddInfrastructure(IConfiguration configuration)
        {
            services.AddPersistence(configuration);
            services.AddProviders();
            return services;
        }

        private void AddPersistence(IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString(
                WaybillDatabase.ConnectionStringName
            )
                ?? throw new InvalidOperationException(
                    $"The connection string '{WaybillDatabase.ConnectionStringName}' is not configured."
                );

            services
                .AddOptions<PickupSlotOptions>()
                .BindConfiguration(PickupSlotOptions.Section)
                .ValidateDataAnnotations()
                .Validate(o => o.FirstDate != default, "The first pickup date is not configured.")
                .ValidateOnStart();
            services.AddSingleton(sp => new DatabaseSeeder(
                sp.GetRequiredService<IOptions<PickupSlotOptions>>().Value,
                sp.GetRequiredService<TimeProvider>()
            ));

            services.AddDbContextPool<WaybillDbContext>(
                (serviceProvider, options) =>
                    WaybillDatabase
                        .Configure(
                            (DbContextOptionsBuilder<WaybillDbContext>)options,
                            connectionString
                        )
                        .UseAsyncSeeding(
                            (dbContext, _, cancellationToken) =>
                                serviceProvider
                                    .GetRequiredService<DatabaseSeeder>()
                                    .SeedAsync(dbContext, cancellationToken)
                        )
            );
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new DatabaseTimeProvider()));
            services.AddHostedService<DatabaseMigrator<WaybillDbContext>>();
            services.AddHealthChecks().AddDbContextCheck<WaybillDbContext>();
            services.AddOpenTelemetry().WithTracing(tracing => tracing.AddNpgsql());

            services.AddScoped<IUnitOfWork, EfUnitOfWork>();
            services.AddScoped<IShipmentRepository, ShipmentRepository>();
            services.AddScoped<IPaymentRepository, PaymentRepository>();
            services.AddScoped<IDeliveryJobRepository, DeliveryJobRepository>();
            services.AddScoped<IPickupSlotRepository, PickupSlotRepository>();
            services.AddScoped<ITariffRepository, TariffRepository>();
            services.AddScoped<ITrackingEventRepository, TrackingEventRepository>();
            services.AddScoped<INotificationRepository, NotificationRepository>();
        }

        private void AddProviders()
        {
            services.AddProvider<IPaymentProvider, PaymentProviderClient>(
                ProviderOptions.PaymentProvider
            );
            services.AddProvider<INotificationProvider, NotificationProviderClient>(
                ProviderOptions.NotificationProvider
            );
            services.AddProvider<IPricing, PricingClient>(ProviderOptions.Pricing);
        }

        private void AddProvider<TProvider, TClient>(string section)
            where TProvider : class
            where TClient : class, TProvider
        {
            services
                .AddOptions<ProviderOptions>(section)
                .BindConfiguration(section)
                .ValidateDataAnnotations()
                .ValidateOnStart();
            services
                .AddHttpClient<TProvider, TClient>(section, (serviceProvider, httpClient) =>
                    httpClient.BaseAddress = serviceProvider
                        .GetRequiredService<IOptionsMonitor<ProviderOptions>>()
                        .Get(section)
                        .BaseAddress
                )
                .AddProviderResilience();
        }
    }
}
