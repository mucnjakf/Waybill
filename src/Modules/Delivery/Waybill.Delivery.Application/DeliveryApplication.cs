using Microsoft.Extensions.DependencyInjection;

namespace Waybill.Delivery.Application;

public static class DeliveryApplication
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers Delivery's use cases, the pickup scheduler and the handlers of other modules'
        /// pickup and redirect requests.
        /// </summary>
        public IServiceCollection AddDeliveryApplication()
        {
            services.AddScoped<ListPickupSlots>();
            services.AddScoped<ConfirmPickup>();
            services.AddScoped<RecordDeliveryAttempt>();
            services.AddScoped<PickupScheduler>();
            services.AddScoped<FindPickupSlotHandler>();
            services.AddScoped<SchedulePickupHandler>();
            services.AddScoped<CancelPickupHandler>();
            services.AddScoped<RedirectDeliveryHandler>();
            return services;
        }
    }
}
