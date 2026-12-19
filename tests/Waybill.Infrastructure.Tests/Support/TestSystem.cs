using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Waybill.Application;
using Waybill.Infrastructure.Messaging;
using Waybill.Infrastructure.Persistence;
using Wolverine;

namespace Waybill.Infrastructure.Tests.Support;

/// <summary>
/// The application and the infrastructure, registered as the API registers them, in a host against a
/// fresh migrated database and an empty broker. Tests replace services, such as the provider clients,
/// through <c>configure</c>.
/// </summary>
internal sealed class TestSystem(IHost host) : IAsyncDisposable
{
    public static readonly DateOnly FirstPickupDate = new(2027, 1, 4);

    public const int PickupDays = 2;

    public static async Task<TestSystem> StartAsync(
        PostgresFixture postgres,
        Action<IServiceCollection>? configure = null,
        int slotCapacity = 10
    )
    {
        var broker = (await TestContext.Current.GetFixture<RabbitMqFixture>())!;
        // Development: the test's event handler is compiled at runtime.
        var builder = Host.CreateEmptyApplicationBuilder(
            new HostApplicationBuilderSettings { EnvironmentName = Environments.Development }
        );
        builder.Configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:waybill"] = postgres.NewDatabase(),
                ["ConnectionStrings:rabbitmq"] = await broker.NewVirtualHostAsync(),
                ["Waybill:PickupSlots:FirstDate"] = "2027-01-04",
                ["Waybill:PickupSlots:Days"] = $"{PickupDays}",
                ["Waybill:PickupSlots:Capacity"] = $"{slotCapacity}",
                ["Waybill:PaymentProvider:BaseAddress"] = "http://payments.test",
            }
        );
        builder.Services.AddLogging();
        builder.Services.AddApplication();
        builder.Services.AddInfrastructure(builder.Configuration, typeof(TestSystem).Assembly);
        builder.Services.AddSingleton<PublishedEvents>();
        builder.Services.ConfigureWolverine(options =>
            options.AddEventConsumer("published", typeof(PublishedEventsConsumer))
        );
        builder.Services.AddWolverineRuntimeCompilation();
        configure?.Invoke(builder.Services);
        builder.ConfigureContainer(
            new DefaultServiceProviderFactory(
                new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }
            )
        );

        var host = builder.Build();
        await host.StartAsync();
        return new TestSystem(host);
    }

    public IServiceProvider Services => host.Services;

    public PublishedEvents Published => Services.GetRequiredService<PublishedEvents>();

    /// <summary>Runs one unit of work in its own scope, as one request does.</summary>
    public async Task<T> InScopeAsync<T>(Func<IServiceProvider, Task<T>> work)
    {
        await using var scope = Services.CreateAsyncScope();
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

    public async ValueTask DisposeAsync()
    {
        await host.StopAsync();
        host.Dispose();
    }
}
