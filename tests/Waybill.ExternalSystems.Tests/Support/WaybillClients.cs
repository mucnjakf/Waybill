using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Waybill.Billing.Infrastructure;
using Waybill.BuildingBlocks.Infrastructure;
using Waybill.Notifications.Infrastructure;

namespace Waybill.ExternalSystems.Tests.Support;

/// <summary>
/// The provider clients exactly as Waybill registers them, resilience included, sending their
/// requests to the mock in process instead of over the network.
/// </summary>
internal static class WaybillClients
{
    public static ServiceProvider For(MockFactory mock)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:waybill"] = "Host=unused",
                    ["ConnectionStrings:rabbitmq"] = "amqp://unused",
                    ["Waybill:PaymentProvider:BaseAddress"] = "http://localhost",
                    ["Waybill:NotificationProvider:BaseAddress"] = "http://localhost",
                }
            )
            .Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddNotificationsModule(configuration);
        services.AddBillingModule(configuration);
        services.AddHostInfrastructure(configuration, typeof(WaybillClients).Assembly);
        services.ConfigureHttpClientDefaults(http =>
            http.ConfigurePrimaryHttpMessageHandler(() => mock.Server.CreateHandler())
        );
        return services.BuildServiceProvider();
    }
}
