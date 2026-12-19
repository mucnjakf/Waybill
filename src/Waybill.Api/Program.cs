using Waybill.BuildingBlocks.Hosting;
using Waybill.Delivery.Api;
using Waybill.Delivery.Infrastructure;
using Waybill.Shipments.Api;
using Waybill.Shipments.Infrastructure;

return await ServiceHost.RunAsync(
    args,
    typeof(Program).Assembly,
    (services, configuration) =>
    {
        // Shipments comes first: its migrations are the monolith's, and the other modules take their
        // tables over from that schema.
        services.AddShipmentsModule(configuration);
        services.AddDeliveryModule(configuration);
        services.AddOpenApi();
    },
    app =>
    {
        app.MapShipmentEndpoints();
        app.MapDeliveryEndpoints();
    }
);
