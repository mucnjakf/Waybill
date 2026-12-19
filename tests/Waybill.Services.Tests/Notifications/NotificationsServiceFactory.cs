extern alias notifications;

using JasperFx.CommandLine;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;
using Waybill.Notifications.Application;

[assembly: AssemblyFixture(
    typeof(Waybill.Services.Tests.Notifications.NotificationsServiceFactory)
)]

namespace Waybill.Services.Tests.Notifications;

/// <summary>
/// The Notifications service as it is deployed, on PostgreSQL and RabbitMQ containers, with the
/// notification provider replaced by a fake. No other service runs.
/// </summary>
public sealed class NotificationsServiceFactory
    : WebApplicationFactory<notifications::Program>,
        IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:19").Build();

    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4.4").Build();

    public Uri Broker => new(_rabbitMq.GetConnectionString());

    public async ValueTask InitializeAsync()
    {
        // Program hands its arguments to the JasperFx command runner, which starts the host only
        // when told to under a test server.
        JasperFxEnvironment.AutoStartHost = true;
        await Task.WhenAll(_postgres.StartAsync(), _rabbitMq.StartAsync());
        _ = Server; // starts the host, which migrates the database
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
            services.Replace(
                ServiceDescriptor.Singleton<INotificationProvider>(new FakeNotificationProvider())
            )
        );
    }
}
