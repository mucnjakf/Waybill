using Waybill.BuildingBlocks.Hosting;
using Waybill.Delivery.Api;
using Waybill.Delivery.Infrastructure;

return await ServiceHost.RunAsync(
    args,
    typeof(Program).Assembly,
    (services, configuration) =>
    {
        services.AddDeliveryModule(configuration);
        services.AddOpenApi();
    },
    app =>
    {
        app.MapDeliveryEndpoints();
        app.MapInternalDeliveryEndpoints();
    }
);
