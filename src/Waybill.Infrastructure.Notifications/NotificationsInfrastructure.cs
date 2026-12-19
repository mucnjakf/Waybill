using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Waybill.Application.Notifications;
using Waybill.Infrastructure.Messaging;
using Waybill.Infrastructure.Notifications.Persistence;
using Waybill.Infrastructure.Notifications.Providers;
using Waybill.Infrastructure.Persistence;
using Waybill.Infrastructure.Providers;
using Wolverine;

namespace Waybill.Infrastructure.Notifications;

public static class NotificationsInfrastructure
{
    private const string Queue = "notifications";

    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers Notifications' use cases, database, repositories and provider client, and its
        /// consumer of the monolith's events. The database is migrated when the host starts.
        /// </summary>
        public IServiceCollection AddNotifications(
            IConfiguration configuration,
            Assembly hostAssembly
        )
        {
            var connectionString = configuration.GetConnectionString(
                NotificationsDatabase.ConnectionStringName
            )
                ?? throw new InvalidOperationException(
                    $"The connection string '{NotificationsDatabase.ConnectionStringName}' is not configured."
                );

            services.AddScoped<ListNotifications>();
            services.AddScoped<NotificationSender>();
            services.AddDbContextPool<NotificationsDbContext>(options =>
                NotificationsDatabase.Configure(
                    (DbContextOptionsBuilder<NotificationsDbContext>)options,
                    connectionString
                )
            );
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new DatabaseTimeProvider()));
            services.AddHostedService<DatabaseMigrator<NotificationsDbContext>>();
            services.AddMessaging(configuration, connectionString, hostAssembly);
            services.ConfigureWolverine(options =>
                options.AddEventConsumer(Queue, typeof(NotificationSender))
            );
            services.AddHealthChecks().AddDbContextCheck<NotificationsDbContext>();
            services.AddOpenTelemetry().WithTracing(tracing => tracing.AddNpgsql());

            services.AddScoped<INotificationsUnitOfWork, NotificationsUnitOfWork>();
            services.AddScoped<INotificationRepository, NotificationRepository>();
            services.AddScoped<IShipmentContactsRepository, ShipmentContactsRepository>();
            services.AddProviderClient<INotificationProvider, NotificationProviderClient>(
                NotificationProviderClient.Section
            );
            return services;
        }
    }
}
