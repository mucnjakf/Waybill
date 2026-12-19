using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Waybill.Billing.Infrastructure;
using Waybill.Billing.Infrastructure.Persistence;
using Waybill.BuildingBlocks.Infrastructure;
using Waybill.Delivery.Infrastructure;
using Waybill.Delivery.Infrastructure.Persistence;
using Waybill.Infrastructure.Tests.Providers;
using Waybill.Notifications.Infrastructure;
using Waybill.Notifications.Infrastructure.Persistence;
using Waybill.Pricing.Infrastructure;
using Waybill.Pricing.Infrastructure.Persistence;
using Waybill.Shipments.Application;
using Waybill.Shipments.Infrastructure;
using Waybill.Shipments.Infrastructure.Modules;
using Waybill.Shipments.Infrastructure.Persistence;
using Waybill.Tracking.Infrastructure;
using Waybill.Tracking.Infrastructure.Persistence;
using Wolverine;
using Wolverine.Tracking;

namespace Waybill.Infrastructure.Tests.Support;

/// <summary>
/// The modules and what they share, registered as the API registers them, in a host against a
/// fresh migrated database and an empty broker. What goes over HTTP between the
/// services is answered by fakes: the quote, and the check of the pickup slot, which every slot passes.
/// Tests replace other services, such as the provider clients, through <c>configure</c>.
/// </summary>
internal sealed class TestSystem(IHost host) : IAsyncDisposable
{
    public static readonly DateOnly FirstPickupDate = new(2027, 1, 4);

    public const int PickupDays = 2;

    /// <summary>
    /// How long a unit of work may take, including every message it causes. The first message of a
    /// handler compiles the handler's code, which takes a few seconds.
    /// </summary>
    private static readonly TimeSpan MessagingTimeout = TimeSpan.FromSeconds(30);

    public static async Task<TestSystem> StartAsync(
        PostgresFixture postgres,
        Action<IServiceCollection>? configure = null,
        int slotCapacity = 10,
        string? connectionString = null
    )
    {
        var broker = (await TestContext.Current.GetFixture<RabbitMqFixture>())!;
        // Development: the handlers are compiled at runtime here; the API runs generated code.
        var builder = Host.CreateEmptyApplicationBuilder(
            new HostApplicationBuilderSettings { EnvironmentName = Environments.Development }
        );
        builder.Configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:waybill"] = connectionString ?? postgres.NewDatabase(),
                ["ConnectionStrings:rabbitmq"] = await broker.NewVirtualHostAsync(),
                ["Waybill:PickupSlots:FirstDate"] = "2027-01-04",
                ["Waybill:PickupSlots:Days"] = $"{PickupDays}",
                ["Waybill:PickupSlots:Capacity"] = $"{slotCapacity}",
                ["Waybill:PaymentProvider:BaseAddress"] = "http://payments.test",
                ["Waybill:NotificationProvider:BaseAddress"] = "http://notifications.test",
                ["Waybill:Pricing:BaseAddress"] = "http://pricing.test",
                ["Waybill:Delivery:BaseAddress"] = "http://delivery.test",
            }
        );
        builder.Services.AddLogging();
        builder.Services.AddShipmentsModule(builder.Configuration);
        builder.Services.AddPricingModule(builder.Configuration);
        builder.Services.AddTrackingModule(builder.Configuration);
        builder.Services.AddNotificationsModule(builder.Configuration);
        builder.Services.AddBillingModule(builder.Configuration);
        builder.Services.AddDeliveryModule(builder.Configuration);
        builder.Services.AddHostInfrastructure(builder.Configuration, typeof(TestSystem).Assembly);
        builder.Services.AddWolverineRuntimeCompilation();
        builder.Services.AddSchemaGuards();
        builder.Services.Replace(ServiceDescriptor.Singleton<IPricing, FakePricing>());
        builder
            .Services.AddHttpClient(DeliveryClient.Section)
            .ConfigurePrimaryHttpMessageHandler(() =>
                new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.NoContent))
            );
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

    /// <summary>
    /// Runs one unit of work in its own scope, as one request does, and waits until every message it
    /// caused has been handled. Fails if a handler throws.
    /// </summary>
    public async Task<T> InScopeAsync<T>(Func<IServiceProvider, Task<T>> work)
    {
        T result = default!;
        await TrackAsync(async provider => result = await work(provider));
        return result;
    }

    public Task InScopeAsync(Func<IServiceProvider, Task> work) => TrackAsync(work);

    /// <summary>
    /// Runs one unit of work like <see cref="InScopeAsync{T}"/> and returns what the messaging did
    /// because of it.
    /// </summary>
    public Task<ITrackedSession> TrackAsync(
        Func<IServiceProvider, Task> work,
        Action<TrackedSessionConfiguration>? configure = null
    )
    {
        var session = host.TrackActivity(MessagingTimeout)
            .IncludeExternalTransports()
            .WaitForCondition(new EveryMessageIsHandled());
        configure?.Invoke(session);
        return session.ExecuteAndWaitAsync(
            (Func<IMessageContext, Task>)(
                async _ =>
                {
                    await using var scope = host.Services.CreateAsyncScope();
                    await work(scope.ServiceProvider);
                }
            )
        );
    }

    /// <summary>
    /// Reads Shipments' schema with a fresh context, so that nothing comes from the change tracker.
    /// </summary>
    public async Task<T> QueryAsync<T>(Func<ShipmentsDbContext, Task<T>> query)
    {
        await using var scope = host.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<ShipmentsDbContext>());
    }

    /// <summary>Reads Pricing's schema with a fresh context.</summary>
    public async Task<T> QueryPricingAsync<T>(Func<PricingDbContext, Task<T>> query)
    {
        await using var scope = host.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<PricingDbContext>());
    }

    /// <summary>Reads Tracking's schema with a fresh context.</summary>
    public async Task<T> QueryTrackingAsync<T>(Func<TrackingDbContext, Task<T>> query)
    {
        await using var scope = host.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<TrackingDbContext>());
    }

    /// <summary>Reads Notifications' schema with a fresh context.</summary>
    public async Task<T> QueryNotificationsAsync<T>(Func<NotificationsDbContext, Task<T>> query)
    {
        await using var scope = host.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<NotificationsDbContext>());
    }

    /// <summary>Reads Billing's schema with a fresh context.</summary>
    public async Task<T> QueryBillingAsync<T>(Func<BillingDbContext, Task<T>> query)
    {
        await using var scope = host.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<BillingDbContext>());
    }

    /// <summary>Reads Delivery's schema with a fresh context.</summary>
    public async Task<T> QueryDeliveryAsync<T>(Func<DeliveryDbContext, Task<T>> query)
    {
        await using var scope = host.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<DeliveryDbContext>());
    }

    public async ValueTask DisposeAsync()
    {
        await host.StopAsync();
        host.Dispose();
    }
}
