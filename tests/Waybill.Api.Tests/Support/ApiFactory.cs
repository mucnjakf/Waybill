using JasperFx.CommandLine;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;
using Waybill.Billing.Application;
using Waybill.Notifications.Application;

[assembly: AssemblyFixture(typeof(Waybill.Api.Tests.Support.ApiFactory))]

namespace Waybill.Api.Tests.Support;

/// <summary>
/// The API host as it is deployed, on PostgreSQL and RabbitMQ containers, with the external providers replaced
/// by fakes the tests can steer.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:19").Build();

    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4.4").Build();

    public FakePaymentProvider PaymentProvider { get; } = new();

    public async ValueTask InitializeAsync()
    {
        // Program hands its arguments to the JasperFx command runner, which starts the host only
        // when told to under a test server.
        JasperFxEnvironment.AutoStartHost = true;
        await Task.WhenAll(_postgres.StartAsync(), _rabbitMq.StartAsync());
        _ = Server; // starts the host, which migrates and seeds the database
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
        builder.UseSetting("Waybill:PickupSlots:FirstDate", TestData.FirstPickupDate.ToString("O"));
        builder.UseSetting("Waybill:PickupSlots:Days", "2");
        builder.UseSetting("Waybill:PickupSlots:Capacity", "1000");
        builder.ConfigureTestServices(services =>
        {
            services.Replace(ServiceDescriptor.Singleton<IPaymentProvider>(PaymentProvider));
            services.Replace(
                ServiceDescriptor.Singleton<INotificationProvider>(new FakeNotificationProvider())
            );
        });
    }
}
