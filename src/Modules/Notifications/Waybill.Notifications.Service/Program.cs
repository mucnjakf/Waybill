using Waybill.BuildingBlocks.Hosting;
using Waybill.Notifications.Api;
using Waybill.Notifications.Infrastructure;

return await ServiceHost.RunAsync(
    args,
    typeof(Program).Assembly,
    (services, configuration) =>
    {
        services.AddNotificationsModule(configuration);
        services.AddOpenApi();
    },
    app => app.MapNotificationEndpoints()
);
