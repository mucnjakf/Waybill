using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Waybill.Billing.Contracts;
using Waybill.SharedKernel;
using Wolverine;

namespace Waybill.Api.Tests.Support;

/// <summary>
/// The Billing service as a booking sees it: takes the payment requests from their queue and puts the
/// decisions into theirs. It authorises every payment except one amount, which
/// <see cref="FakePricing"/> quotes for one weight, so a test can provoke a refusal without shared
/// state.
/// </summary>
internal sealed class FakeBilling(IConfiguration configuration, IServiceScopeFactory scopes)
    : BackgroundService
{
    public const decimal DeclinedAmount = 26.88m;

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
            await DecideAsync(message.Body);
            await channel.BasicAckAsync(message.DeliveryTag, multiple: false, stoppingToken);
        };
        await channel.BasicConsumeAsync(
            typeof(AuthorizePayment).FullName!,
            autoAck: false,
            requests,
            stoppingToken
        );
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    /// <summary>The JSON is read here as text: it is what another service receives.</summary>
    private Task DecideAsync(ReadOnlyMemory<byte> message)
    {
        using var request = JsonDocument.Parse(message);
        var shipmentId = ShipmentId.From(request.RootElement.GetProperty("shipmentId").GetGuid());
        var amount = request.RootElement.GetProperty("amount").GetProperty("amount").GetDecimal();
        return amount == DeclinedAmount
            ? AnswerAsync(new PaymentRefused(shipmentId, "Card expired"))
            : AnswerAsync(new PaymentAuthorized(shipmentId));
    }

    private async Task AnswerAsync<TDecision>(TDecision decision)
        where TDecision : IPaymentDecision
    {
        await using var scope = scopes.CreateAsyncScope();
        await scope
            .ServiceProvider.GetRequiredService<IMessageBus>()
            .EndpointFor(new Uri($"rabbitmq://queue/{typeof(TDecision).FullName}"))
            .SendAsync(decision);
    }
}
