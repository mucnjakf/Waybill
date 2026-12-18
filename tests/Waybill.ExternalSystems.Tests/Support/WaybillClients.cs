using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Waybill.Application;
using Waybill.Billing.Infrastructure;
using Waybill.Infrastructure;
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
                    ["Waybill:PickupSlots:FirstDate"] = "2027-01-04",
                    ["Waybill:PickupSlots:Days"] = "1",
                    ["Waybill:PaymentProvider:BaseAddress"] = "http://localhost",
                    ["Waybill:NotificationProvider:BaseAddress"] = "http://localhost",
                }
            )
            .Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddApplication();
        services.AddInfrastructure(configuration, typeof(WaybillClients).Assembly);
        services.AddNotificationsModule(configuration);
        services.AddBillingModule(configuration);
        services.ConfigureHttpClientDefaults(http =>
            http.ConfigurePrimaryHttpMessageHandler(() => mock.Server.CreateHandler())
        );
        return services.BuildServiceProvider();
    }
}
