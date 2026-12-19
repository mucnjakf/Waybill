using Waybill.BuildingBlocks.Hosting;
using Waybill.Shipments.Api;
using Waybill.Shipments.Infrastructure;

return await ServiceHost.RunAsync(
    args,
    typeof(Program).Assembly,
    (services, configuration) =>
    {
        services.AddShipmentsModule(configuration);
        services.AddOpenApi();
    },
    app => app.MapShipmentEndpoints()
);
