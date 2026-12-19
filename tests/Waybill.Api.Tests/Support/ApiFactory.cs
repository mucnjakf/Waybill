using JasperFx.CommandLine;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;
using Waybill.SharedKernel;
using Waybill.Shipments.Application;
using Wolverine;

[assembly: AssemblyFixture(typeof(Waybill.Api.Tests.Support.ApiFactory))]

namespace Waybill.Api.Tests.Support;

/// <summary>
/// The API host as it is deployed, on PostgreSQL and RabbitMQ containers, with the Pricing, the
/// Billing and the Delivery service replaced by fakes the tests can steer.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:19").Build();

    /// <summary>
    /// The broker is started again when it dies. The container lives on, because a restarted one
    /// would get another port.
    /// </summary>
    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4.4")
        .WithEntrypoint("bash", "-c")
        .WithCommand("while true; do docker-entrypoint.sh rabbitmq-server; done")
        .Build();

    public async ValueTask InitializeAsync()
    {
        // Program hands its arguments to the JasperFx command runner, which starts the host only
        // when told to under a test server.
        JasperFxEnvironment.AutoStartHost = true;
        await Task.WhenAll(_postgres.StartAsync(), _rabbitMq.StartAsync());
        _ = Server; // starts the host, which migrates and seeds the database
    }

    /// <summary>The broker still accepts data, but reads none of it.</summary>
    public Task FreezeBrokerAsync() => SignalBrokerAsync("STOP");

    /// <summary>Kills the broker, which then takes a few seconds to start again.</summary>
    public Task CrashBrokerAsync() => SignalBrokerAsync("KILL");

    private async Task SignalBrokerAsync(string signal)
    {
        var result = await _rabbitMq.ExecAsync(["pkill", $"-{signal}", "beam.smp"]);
        result.ExitCode.Should().Be(0, result.Stderr);
    }

    /// <summary>Publishes an event as another service does.</summary>
    public async Task PublishAsync(IIntegrationEvent integrationEvent)
    {
        await using var scope = Services.CreateAsyncScope();
        await scope
            .ServiceProvider.GetRequiredService<IMessageBus>()
            .PublishAsync(integrationEvent);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
        await _rabbitMq.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:waybill", _postgres.GetConnectionString());
        builder.UseSetting("ConnectionStrings:rabbitmq", _rabbitMq.GetConnectionString());
        builder.ConfigureTestServices(services =>
        {
            services.Replace(ServiceDescriptor.Singleton<IPricing>(new FakePricing()));
            services.AddHostedService<FakeBilling>();
            services.AddSingleton<FakeDelivery>();
            services.AddHostedService(provider => provider.GetRequiredService<FakeDelivery>());
            services.Replace(
                ServiceDescriptor.Singleton<IDelivery>(provider =>
                    provider.GetRequiredService<FakeDelivery>()
                )
            );
        });
    }
}
