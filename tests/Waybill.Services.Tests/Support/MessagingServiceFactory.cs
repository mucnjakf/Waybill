using JasperFx.CommandLine;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.RabbitMq;
using Waybill.SharedKernel;
using Wolverine;

namespace Waybill.Services.Tests.Support;

/// <summary>
/// A service that handles messages, on a RabbitMQ container of its own as well. The tests send the
/// messages the other services would.
/// </summary>
public abstract class MessagingServiceFactory<TProgram> : ServiceFactory<TProgram>
    where TProgram : class
{
    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4.4").Build();

    public Uri Broker => new(_rabbitMq.GetConnectionString());

    public override async ValueTask InitializeAsync()
    {
        // Program hands its arguments to the JasperFx command runner, which starts the host only
        // when told to under a test server.
        JasperFxEnvironment.AutoStartHost = true;
        await _rabbitMq.StartAsync();
        await base.InitializeAsync();
    }

    public async Task PublishAsync(IIntegrationEvent integrationEvent)
    {
        await using var scope = Services.CreateAsyncScope();
        await scope
            .ServiceProvider.GetRequiredService<IMessageBus>()
            .PublishAsync(integrationEvent);
    }

    /// <summary>Puts a command into its queue at the broker, from which the service takes it.</summary>
    public async Task SendAsync<TCommand>(TCommand command)
    {
        await using var scope = Services.CreateAsyncScope();
        await scope
            .ServiceProvider.GetRequiredService<IMessageBus>()
            .EndpointFor(new Uri($"rabbitmq://queue/{typeof(TCommand).FullName}"))
            .SendAsync(command);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _rabbitMq.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("ConnectionStrings:rabbitmq", _rabbitMq.GetConnectionString());
    }
}
