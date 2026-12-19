using Waybill.Billing.Api;
using Waybill.Billing.Infrastructure;
using Waybill.BuildingBlocks.Hosting;

return await ServiceHost.RunAsync(
    args,
    typeof(Program).Assembly,
    (services, configuration) =>
    {
        services.AddBillingModule(configuration);
        services.AddOpenApi();
    },
    app => app.MapBillingEndpoints()
);
