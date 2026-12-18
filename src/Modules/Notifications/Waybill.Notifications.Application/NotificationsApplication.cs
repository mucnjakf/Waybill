using Microsoft.Extensions.DependencyInjection;

namespace Waybill.Notifications.Application;

public static class NotificationsApplication
{
    extension(IServiceCollection services)
    {
        /// <summary>Registers Notifications' use case and the handler of the events it reports.</summary>
        public IServiceCollection AddNotificationsApplication()
        {
            services.AddScoped<ListNotifications>();
            services.AddScoped<NotificationSender>();
            return services;
        }
    }
}
