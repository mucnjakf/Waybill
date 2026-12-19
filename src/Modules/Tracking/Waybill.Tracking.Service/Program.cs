using Waybill.BuildingBlocks.Hosting;
using Waybill.Tracking.Api;
using Waybill.Tracking.Infrastructure;

return await ServiceHost.RunAsync(
    args,
    typeof(Program).Assembly,
    (services, configuration) =>
    {
        services.AddTrackingModule(configuration);
        services.AddOpenApi();
    },
    app => app.MapTrackingEndpoints()
);
