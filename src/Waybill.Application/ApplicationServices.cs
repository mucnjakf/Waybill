using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Waybill.Application.Billing;
using Waybill.Application.Common.Events;
using Waybill.Application.Delivery;
using Waybill.Application.Pricing;
using Waybill.Application.Shipments;
using Waybill.Application.Tracking;
using Waybill.Domain.Delivery.Events;
using Waybill.Domain.Shipments.Events;

namespace Waybill.Application;

public static class ApplicationServices
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the use cases and the event handlers. The repositories, the unit of work and the
        /// provider clients come from the infrastructure.
        /// </summary>
        public IServiceCollection AddApplication()
        {
            services.TryAddSingleton(TimeProvider.System);
            services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();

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

            // Handlers run in registration order: state changes first.
            services.AddScoped<IDomainEventHandler<ShipmentConfirmed>, TrackingTimelineUpdater>();

            services.AddScoped<IDomainEventHandler<ShipmentCancelled>, PaymentSettlement>();
            services.AddScoped<IDomainEventHandler<ShipmentCancelled>, TrackingTimelineUpdater>();

            services.AddScoped<IDomainEventHandler<ParcelPickedUp>, ShipmentProgress>();
            services.AddScoped<IDomainEventHandler<ParcelPickedUp>, PaymentSettlement>();
            services.AddScoped<IDomainEventHandler<ParcelPickedUp>, TrackingTimelineUpdater>();

            services.AddScoped<
                IDomainEventHandler<DeliveryAttemptFailed>,
                TrackingTimelineUpdater
            >();

            services.AddScoped<IDomainEventHandler<ParcelDelivered>, ShipmentProgress>();
            services.AddScoped<IDomainEventHandler<ParcelDelivered>, TrackingTimelineUpdater>();

            return services;
        }
    }
}
