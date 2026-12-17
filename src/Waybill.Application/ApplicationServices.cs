using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Waybill.Application.Billing;
using Waybill.Application.Delivery;
using Waybill.Application.Notifications;
using Waybill.Application.Pricing;
using Waybill.Application.Shipments;
using Waybill.Application.Tracking;

namespace Waybill.Application;

public static class ApplicationServices
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the use cases and the event handlers. The repositories, the unit of work, the
        /// provider clients and the messaging that delivers the events to the handlers come from the
        /// infrastructure.
        /// </summary>
        public IServiceCollection AddApplication()
        {
            services.TryAddSingleton(TimeProvider.System);

            services.AddScoped<BookShipment>();
            services.AddScoped<CancelShipment>();
            services.AddScoped<GetShipment>();
            services.AddScoped<GetQuote>();
            services.AddScoped<PaymentAuthorizer>();
            services.AddScoped<PickupScheduler>();
            services.AddScoped<ListTariffs>();
            services.AddScoped<GetPayment>();
            services.AddScoped<ListPickupSlots>();
            services.AddScoped<ConfirmPickup>();
            services.AddScoped<RecordDeliveryAttempt>();
            services.AddScoped<GetTrackingTimeline>();
            services.AddScoped<ListNotifications>();

            services.AddScoped<ShipmentProgress>();
            services.AddScoped<PaymentSettlement>();
            services.AddScoped<TrackingTimelineUpdater>();
            services.AddScoped<NotificationSender>();

            return services;
        }
    }
}
