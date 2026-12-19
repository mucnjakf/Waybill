using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RabbitMQ.Client;
using Waybill.Api.Notifications;
using Waybill.Application.Common.Events;
using Waybill.Delivery.Contracts;
using Waybill.Domain.Common;
using Waybill.Domain.Notifications;
using Waybill.Infrastructure.Notifications.Persistence;
using Waybill.Shipments.Contracts;
using Wolverine;

namespace Waybill.Notifications.Service.Tests;

/// <summary>
/// The service on its own: what it learns comes over the broker, as the monolith publishes it.
/// </summary>
public sealed class NotificationsServiceTests(NotificationsServiceFactory service)
{
    private static readonly DateTimeOffset Now = new(2027, 1, 4, 9, 0, 0, TimeSpan.Zero);

    private readonly HttpClient _client = service.CreateClient();

    private readonly ShipmentId _shipmentId = ShipmentId.New(Now);

    private readonly TrackingNumber _trackingNumber = TrackingNumber.New();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private ShipmentConfirmed Confirmed =>
        new(
            _shipmentId.Value,
            _trackingNumber.Value,
            new ContactDetails("ana.horvat@example.com", "ivo.ivic@example.com", "+385922222222"),
            Now
        );

    private ParcelPickedUp PickedUp => new(_shipmentId.Value, _trackingNumber.Value, "C11-1", Now);

    [Fact]
    public async Task Every_milestone_of_a_shipment_is_notified()
    {
        await PublishAsync(Confirmed);
        await NotifiedAsync(1);
        await PublishAsync(PickedUp);
        await NotifiedAsync(2);
        await PublishAsync(
            new DeliveryAttemptFailed(
                _shipmentId.Value,
                _trackingNumber.Value,
                1,
                "Nobody at home",
                Now
            )
        );
        await NotifiedAsync(3);
        await PublishAsync(
            new ParcelDelivered(_shipmentId.Value, _trackingNumber.Value, "Ivo Ivić", Now)
        );

        var notifications = await NotifiedAsync(4);

        notifications
            .Select(n => n.Template)
            .Should()
            .Equal(
                NotificationTemplate.BookingConfirmed,
                NotificationTemplate.ParcelPickedUp,
                NotificationTemplate.DeliveryAttemptFailed,
                NotificationTemplate.ParcelDelivered
            );
        notifications.Should().OnlyContain(n => n.Status == NotificationStatus.Sent);
    }

    /// <summary>
    /// After an outage a later event can overtake the confirmation, which still waits in the outbox.
    /// </summary>
    [Fact]
    public async Task An_event_that_arrives_before_the_confirmation_is_notified_after_it()
    {
        await PublishAsync(PickedUp);
        await WaitingForAnotherAttemptAsync();

        await PublishAsync(Confirmed);

        (await NotifiedAsync(2))
            .Select(n => n.Template)
            .Should()
            .Equal(NotificationTemplate.BookingConfirmed, NotificationTemplate.ParcelPickedUp);
    }

    [Fact]
    public async Task An_event_delivered_twice_is_notified_once()
    {
        await using var connection = await new ConnectionFactory
        {
            Uri = service.Broker,
        }.CreateConnectionAsync(Cancellation);
        await using var channel = await connection.CreateChannelAsync(
            cancellationToken: Cancellation
        );
        var copies = (await channel.QueueDeclareAsync(cancellationToken: Cancellation)).QueueName;
        await channel.QueueBindAsync(
            copies,
            "waybill.events",
            typeof(ShipmentConfirmed).FullName!,
            cancellationToken: Cancellation
        );
        await PublishAsync(Confirmed);
        await NotifiedAsync(1);

        await DeliverAgainAsync(channel, copies);
        // The events of one shipment are handled in order: after the pickup, the copy has been handled.
        await PublishAsync(PickedUp);

        (await NotifiedAsync(2))
            .Select(n => n.Template)
            .Should()
            .Equal(NotificationTemplate.BookingConfirmed, NotificationTemplate.ParcelPickedUp);
    }

    /// <summary>
    /// A crash leaves either the notification and the mark that its event is handled, or neither, so an
    /// event is never applied twice.
    /// </summary>
    [Fact]
    public async Task The_notification_and_the_handled_event_are_saved_in_one_transaction()
    {
        await PublishAsync(Confirmed);
        await NotifiedAsync(1);

        await using var scope = service.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<NotificationsDbContext>().Database;
        var handledWithTheNotification = await database
            .SqlQuery<int>(
                $"""
                SELECT count(*)::int AS "Value"
                FROM notifications.notifications n
                JOIN wolverine.wolverine_incoming_envelopes e ON e.xmin = n.xmin
                WHERE n.shipment_id = {_shipmentId.Value} AND e.status = 'Handled'
                """
            )
            .SingleAsync(Cancellation);

        handledWithTheNotification.Should().Be(1);
    }

    [Fact]
    public async Task The_document_describes_the_operation_of_the_service()
    {
        using var document = JsonDocument.Parse(
            await _client.GetStringAsync("/openapi/v1.json", Cancellation)
        );

        document
            .RootElement.GetProperty("paths")
            .EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject())
            .Select(operation => operation.Value.GetProperty("operationId").GetString())
            .Should()
            .Equal("ListNotifications");
    }

    private async Task PublishAsync(IIntegrationEvent integrationEvent)
    {
        await using var scope = service.Services.CreateAsyncScope();
        await scope
            .ServiceProvider.GetRequiredService<IMessageBus>()
            .PublishAsync(integrationEvent);
    }

    /// <summary>Puts this shipment's message, unchanged, into the service's queue once more.</summary>
    private async Task DeliverAgainAsync(IChannel channel, string copies)
    {
        while (await channel.BasicGetAsync(copies, autoAck: true, Cancellation) is { } message)
        {
            if (Encoding.UTF8.GetString(message.Body.Span).Contains(_trackingNumber.Value))
            {
                await channel.BasicPublishAsync(
                    exchange: "",
                    routingKey: "notifications",
                    mandatory: true,
                    new BasicProperties(message.BasicProperties),
                    message.Body,
                    Cancellation
                );
                return;
            }
        }

        throw new InvalidOperationException("The event was not published to the exchange.");
    }

    private Task<List<NotificationResponse>> NotifiedAsync(int count) =>
        _client.EventuallyAsync<List<NotificationResponse>>(
            $"/api/notifications?shipmentId={_shipmentId.Value}",
            notifications => notifications.Count == count
        );

    /// <summary>Waits until the early event has been put back, to be delivered again later.</summary>
    private async Task WaitingForAnotherAttemptAsync()
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(Cancellation);
        timeout.CancelAfter(HttpPolling.Timeout);
        await using var scope = service.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<NotificationsDbContext>().Database;
        while (
            await database
                .SqlQuery<int>(
                    $"SELECT count(*)::int AS \"Value\" FROM wolverine.wolverine_incoming_envelopes WHERE status = 'Scheduled'"
                )
                .SingleAsync(timeout.Token) == 0
        )
        {
            await Task.Delay(HttpPolling.Interval, timeout.Token);
        }
    }
}
