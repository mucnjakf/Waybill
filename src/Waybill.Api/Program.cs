using Waybill.Billing.Api;
using Waybill.Billing.Infrastructure;
using Waybill.BuildingBlocks.Hosting;
using Waybill.Delivery.Api;
using Waybill.Delivery.Infrastructure;
using Waybill.Notifications.Api;
using Waybill.Notifications.Infrastructure;
using Waybill.Pricing.Api;
using Waybill.Pricing.Infrastructure;
using Waybill.Shipments.Api;
using Waybill.Shipments.Infrastructure;
using Waybill.Tracking.Api;
using Waybill.Tracking.Infrastructure;

return await ServiceHost.RunAsync(
    args,
    typeof(Program).Assembly,
    (services, configuration) =>
    {
        // Shipments comes first: its migrations are the monolith's, and the other modules take their
        // tables over from that schema.
        services.AddShipmentsModule(configuration);
        services.AddPricingModule(configuration);
        services.AddTrackingModule(configuration);
        services.AddNotificationsModule(configuration);
        services.AddBillingModule(configuration);
        services.AddDeliveryModule(configuration);
        services.AddOpenApi();
    },
    app =>
    {
        app.MapTrackingEndpoints();
        app.MapShipmentEndpoints();
        app.MapPricingEndpoints();
        app.MapBillingEndpoints();
        app.MapDeliveryEndpoints();
        app.MapNotificationEndpoints();
    }
);
