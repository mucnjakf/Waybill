using Waybill.Application.Common.Events;
using Waybill.Delivery.Contracts;
using Waybill.Shipments.Contracts;

namespace Waybill.Infrastructure.Tests.Support;

/// <summary>
/// Stands in for the Notifications service: receives what the monolith publishes. Wolverine creates
/// one for each event, so the events are kept in <see cref="PublishedEvents"/>.
/// </summary>
public sealed class PublishedEventsConsumer(PublishedEvents published)
    : IIntegrationEventHandler<ShipmentConfirmed>,
        IIntegrationEventHandler<ShipmentCancelled>,
        IIntegrationEventHandler<ParcelPickedUp>,
        IIntegrationEventHandler<DeliveryAttemptFailed>,
        IIntegrationEventHandler<ParcelDelivered>
{
    public Task HandleAsync(
        ShipmentConfirmed integrationEvent,
        CancellationToken cancellationToken
    ) => AddAsync(integrationEvent);

    public Task HandleAsync(
        ShipmentCancelled integrationEvent,
        CancellationToken cancellationToken
    ) => AddAsync(integrationEvent);

    public Task HandleAsync(ParcelPickedUp integrationEvent, CancellationToken cancellationToken) =>
        AddAsync(integrationEvent);

    public Task HandleAsync(
        DeliveryAttemptFailed integrationEvent,
        CancellationToken cancellationToken
    ) => AddAsync(integrationEvent);

    public Task HandleAsync(
        ParcelDelivered integrationEvent,
        CancellationToken cancellationToken
    ) => AddAsync(integrationEvent);

    private Task AddAsync(IIntegrationEvent integrationEvent)
    {
        published.Add(integrationEvent);
        return Task.CompletedTask;
    }
}
