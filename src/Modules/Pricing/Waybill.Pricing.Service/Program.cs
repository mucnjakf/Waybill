using Waybill.BuildingBlocks.Hosting;
using Waybill.Pricing.Api;
using Waybill.Pricing.Infrastructure;

await ServiceHost.RunAsync(
    args,
    (services, configuration) =>
    {
        services.AddPricingModule(configuration);
        services.AddOpenApi();
    },
    app =>
    {
        app.MapPricingEndpoints();
        app.MapInternalPricingEndpoints();
    }
);
