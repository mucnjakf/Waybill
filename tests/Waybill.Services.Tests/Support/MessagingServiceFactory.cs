using System.Text.Json;
using JasperFx.CommandLine;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using RabbitMQ.Client;
using Testcontainers.RabbitMq;
using Waybill.BuildingBlocks.Infrastructure.Messaging;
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
    /// <summary>
    /// The broker is started again when it dies. The container lives on, because a restarted one
    /// would get another port.
    /// </summary>
    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4.4")
        .WithEntrypoint("bash", "-c")
        .WithCommand("while true; do docker-entrypoint.sh rabbitmq-server; done")
        .Build();

    public Uri Broker => new(_rabbitMq.GetConnectionString());

    public override async ValueTask InitializeAsync()
    {
        // Program hands its arguments to the JasperFx command runner, which starts the host only
        // when told to under a test server.
        JasperFxEnvironment.AutoStartHost = true;
        await _rabbitMq.StartAsync();
        await base.InitializeAsync();
    }

    /// <summary>The broker still accepts data, but reads none of it.</summary>
    public Task FreezeBrokerAsync() => SignalBrokerAsync("STOP");

    /// <summary>Kills the broker, which then takes a few seconds to start again.</summary>
    public Task CrashBrokerAsync() => SignalBrokerAsync("KILL");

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

    /// <summary>
    /// Takes the service's next answer about a shipment from its queue, as the booking saga would. The
    /// tests of a service run one after another, so the answers about other shipments are left over from
    /// earlier ones.
    /// </summary>
    public async Task<JsonElement> AnswerAsync<TAnswer>(ShipmentId shipmentId)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken
        );
        timeout.CancelAfter(HttpPolling.Timeout);
        await using var connection = await new ConnectionFactory
        {
            Uri = Broker,
        }.CreateConnectionAsync(timeout.Token);
        await using var channel = await connection.CreateChannelAsync(
            cancellationToken: timeout.Token
        );
        while (true)
        {
            var message = await channel.BasicGetAsync(
                typeof(TAnswer).FullName!,
                autoAck: true,
                timeout.Token
            );
            if (message is null)
            {
                await Task.Delay(HttpPolling.Interval, timeout.Token);
                continue;
            }

            using var answer = JsonDocument.Parse(message.Body);
            if (answer.RootElement.GetProperty("shipmentId").GetGuid() == shipmentId.Value)
            {
                return answer.RootElement.Clone();
            }
        }
    }

    /// <summary>Sends the service a request and waits for its answer, as another service does.</summary>
    public async Task<TAnswer> AskAsync<TMessage, TAnswer>(TMessage message)
        where TMessage : class
        where TAnswer : class
    {
        await using var scope = Services.CreateAsyncScope();
        return await scope
            .ServiceProvider.GetRequiredService<IMessageBus>()
            .AskServiceAsync<TMessage, TAnswer>(
                message,
                HttpPolling.Timeout,
                TestContext.Current.CancellationToken
            );
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _rabbitMq.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    private async Task SignalBrokerAsync(string signal)
    {
        var result = await _rabbitMq.ExecAsync(["pkill", $"-{signal}", "beam.smp"]);
        result.ExitCode.Should().Be(0, result.Stderr);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("ConnectionStrings:rabbitmq", _rabbitMq.GetConnectionString());
    }
}
