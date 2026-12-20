using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Waybill.Application.Billing;
using Waybill.Application.Common.Events;
using Waybill.Application.Delivery;
using Waybill.Application.Notifications;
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
            services.AddScoped<CollectParcels>();
            services.AddScoped<GetTrackingTimeline>();
            services.AddScoped<ListNotifications>();

            // Handlers run in registration order: state changes first, the external provider last.
            services.AddScoped<IDomainEventHandler<ShipmentConfirmed>, TrackingTimelineUpdater>();
            services.AddScoped<IDomainEventHandler<ShipmentConfirmed>, NotificationSender>();

            services.AddScoped<IDomainEventHandler<ShipmentCancelled>, PaymentSettlement>();
            services.AddScoped<IDomainEventHandler<ShipmentCancelled>, TrackingTimelineUpdater>();
            services.AddScoped<IDomainEventHandler<ShipmentCancelled>, NotificationSender>();

            services.AddScoped<IDomainEventHandler<ParcelPickedUp>, ShipmentProgress>();
            services.AddScoped<IDomainEventHandler<ParcelPickedUp>, PaymentSettlement>();
            services.AddScoped<IDomainEventHandler<ParcelPickedUp>, TrackingTimelineUpdater>();
            services.AddScoped<IDomainEventHandler<ParcelPickedUp>, NotificationSender>();

            services.AddScoped<
                IDomainEventHandler<DeliveryAttemptFailed>,
                TrackingTimelineUpdater
            >();
            services.AddScoped<IDomainEventHandler<DeliveryAttemptFailed>, NotificationSender>();

            services.AddScoped<IDomainEventHandler<ParcelDelivered>, ShipmentProgress>();
            services.AddScoped<IDomainEventHandler<ParcelDelivered>, TrackingTimelineUpdater>();
            services.AddScoped<IDomainEventHandler<ParcelDelivered>, NotificationSender>();

            services.AddScoped<
                IDomainEventHandler<ParcelPlacedInLocker>,
                TrackingTimelineUpdater
            >();
            services.AddScoped<IDomainEventHandler<ParcelPlacedInLocker>, NotificationSender>();

            services.AddScoped<IDomainEventHandler<ParcelCollected>, ShipmentProgress>();
            services.AddScoped<IDomainEventHandler<ParcelCollected>, TrackingTimelineUpdater>();
            services.AddScoped<IDomainEventHandler<ParcelCollected>, NotificationSender>();

            return services;
        }
    }
}
