using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Waybill.BuildingBlocks.Infrastructure.Messaging;
using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.BuildingBlocks.Infrastructure.Providers;
using Waybill.Notifications.Application;
using Waybill.Notifications.Infrastructure.Persistence;
using Waybill.Notifications.Infrastructure.Providers;
using Wolverine;

namespace Waybill.Notifications.Infrastructure;

public static class NotificationsModule
{
    /// <summary>The queue on which Notifications receives the integration events it reports.</summary>
    public static EventConsumer EventConsumer { get; } =
        new("notifications", typeof(NotificationSender));

    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the Notifications module: its use case, its database context and repositories,
        /// the migration of its schema on start, the notification provider's client, and its
        /// consumer of other modules' integration events.
        /// </summary>
        public IServiceCollection AddNotificationsModule(IConfiguration configuration)
        {
            var connectionString = ModuleDatabase.ConnectionString(configuration);

            services.AddNotificationsApplication();
            services.AddDbContextPool<NotificationsDbContext>(options =>
                NotificationsDatabase.Configure(
                    (DbContextOptionsBuilder<NotificationsDbContext>)options,
                    connectionString
                )
            );
            services.AddHostedService<DatabaseMigrator<NotificationsDbContext>>();
            services.AddHealthChecks().AddDbContextCheck<NotificationsDbContext>();
            services.AddScoped<INotificationRepository, NotificationRepository>();
            services.AddScoped<IShipmentContactsRepository, ShipmentContactsRepository>();
            services.AddScoped<INotificationsUnitOfWork, NotificationsUnitOfWork>();
            services.AddProviderClient<INotificationProvider, NotificationProviderClient>(
                NotificationProviderClient.Section
            );
            services.ConfigureWolverine(options => options.AddEventConsumer(EventConsumer));
            return services;
        }
    }
}
