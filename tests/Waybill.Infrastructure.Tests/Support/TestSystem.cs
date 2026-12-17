using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Waybill.Application;
using Waybill.Infrastructure.Persistence;

namespace Waybill.Infrastructure.Tests.Support;

/// <summary>
/// The application and the infrastructure, registered as the API registers them, against a fresh
/// migrated database. Tests replace services, such as the provider clients, through
/// <c>configure</c>.
/// </summary>
internal sealed class TestSystem(ServiceProvider services) : IAsyncDisposable
{
    public static readonly DateOnly FirstPickupDate = new(2027, 1, 4);

    public const int PickupDays = 2;

    public static async Task<TestSystem> StartAsync(
        PostgresFixture postgres,
        Action<IServiceCollection>? configure = null,
        int slotCapacity = 10
    )
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:waybill"] = postgres.NewDatabase(),
                    ["Waybill:PickupSlots:FirstDate"] = "2027-01-04",
                    ["Waybill:PickupSlots:Days"] = $"{PickupDays}",
                    ["Waybill:PickupSlots:Capacity"] = $"{slotCapacity}",
                    ["Waybill:PaymentProvider:BaseAddress"] = "http://payments.test",
                    ["Waybill:NotificationProvider:BaseAddress"] = "http://notifications.test",
                }
            )
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddApplication();
        services.AddInfrastructure(configuration);
        configure?.Invoke(services);

        var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }
        );
        foreach (var hostedService in provider.GetServices<IHostedService>())
        {
            await hostedService.StartAsync(CancellationToken.None);
        }

        return new TestSystem(provider);
    }

    public IServiceProvider Services => services;

    /// <summary>Runs one unit of work in its own scope, as one request does.</summary>
    public async Task<T> InScopeAsync<T>(Func<IServiceProvider, Task<T>> work)
    {
        await using var scope = services.CreateAsyncScope();
        return await work(scope.ServiceProvider);
    }

    public Task InScopeAsync(Func<IServiceProvider, Task> work) =>
        InScopeAsync(async provider =>
        {
            await work(provider);
            return true;
        });

    /// <summary>Reads with a fresh context, so that nothing comes from the change tracker.</summary>
    public Task<T> QueryAsync<T>(Func<WaybillDbContext, Task<T>> query) =>
        InScopeAsync(provider => query(provider.GetRequiredService<WaybillDbContext>()));

    public ValueTask DisposeAsync() => services.DisposeAsync();
}
