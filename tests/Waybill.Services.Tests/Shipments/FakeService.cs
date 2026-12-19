using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Waybill.SharedKernel;
using Wolverine;

namespace Waybill.Services.Tests.Shipments;

/// <summary>
/// Another service as a booking sees it: takes the saga's requests from their queue and puts the
/// decisions into theirs.
/// </summary>
internal abstract class FakeService<TRequest>(
    IConfiguration configuration,
    IServiceScopeFactory scopes
) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var broker = new ConnectionFactory
        {
            Uri = new Uri(configuration.GetConnectionString("rabbitmq")!),
        };
        await using var connection = await broker.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(
            cancellationToken: stoppingToken
        );
        var requests = new AsyncEventingBasicConsumer(channel);
        requests.ReceivedAsync += async (_, message) =>
        {
            using var request = JsonDocument.Parse(message.Body);
            await DecideAsync(
                ShipmentId.From(request.RootElement.GetProperty("shipmentId").GetGuid()),
                request.RootElement
            );
            await channel.BasicAckAsync(message.DeliveryTag, multiple: false, stoppingToken);
        };
        await channel.BasicConsumeAsync(
            typeof(TRequest).FullName!,
            autoAck: false,
            requests,
            stoppingToken
        );
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    /// <param name="shipmentId">The shipment being booked.</param>
    /// <param name="request">The JSON as it is: it is what the other service receives.</param>
    protected abstract Task DecideAsync(ShipmentId shipmentId, JsonElement request);

    protected async Task AnswerAsync<TDecision>(TDecision decision)
    {
        await using var scope = scopes.CreateAsyncScope();
        await scope
            .ServiceProvider.GetRequiredService<IMessageBus>()
            .EndpointFor(new Uri($"rabbitmq://queue/{typeof(TDecision).FullName}"))
            .SendAsync(decision);
    }
}
