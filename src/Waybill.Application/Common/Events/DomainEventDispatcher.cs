using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Waybill.Domain.Billing.Events;
using Waybill.Domain.Common;
using Waybill.Domain.Delivery.Events;
using Waybill.Domain.Shipments.Events;

namespace Waybill.Application.Common.Events;

/// <summary>
/// Dispatches each committed event to every registered <see cref="IDomainEventHandler{TEvent}"/>, in
/// registration order. A failing handler is logged and does not stop the others: the change that
/// raised the event is already committed and stays so.
/// </summary>
/// <remarks>
/// Handlers are resolved when an event is dispatched rather than injected, because handlers save
/// through the unit of work, which in turn depends on this dispatcher.
/// </remarks>
public sealed partial class DomainEventDispatcher(
    IServiceProvider serviceProvider,
    ILogger<DomainEventDispatcher> logger
) : IDomainEventDispatcher
{
    public async Task DispatchAsync(IReadOnlyCollection<IDomainEvent> domainEvents)
    {
        foreach (var domainEvent in domainEvents)
        {
            await DispatchAsync(domainEvent);
        }
    }

    /// <summary>
    /// Turns the runtime type of the event into the static type its handlers are registered for. A
    /// unit test checks that every domain event type has an arm here.
    /// </summary>
    private Task DispatchAsync(IDomainEvent domainEvent) =>
        domainEvent switch
        {
            ShipmentConfirmed e => PublishAsync(e),
            ShipmentRejected e => PublishAsync(e),
            ShipmentCancelled e => PublishAsync(e),
            PaymentCaptured e => PublishAsync(e),
            PaymentVoided e => PublishAsync(e),
            ParcelPickedUp e => PublishAsync(e),
            DeliveryAttemptFailed e => PublishAsync(e),
            ParcelDelivered e => PublishAsync(e),
            ParcelPlacedInLocker e => PublishAsync(e),
            ParcelCollected e => PublishAsync(e),
            DeliveryCancelled e => PublishAsync(e),
            _ => throw new InvalidOperationException(
                $"No dispatch route is defined for {domainEvent.GetType().Name}."
            ),
        };

    private async Task PublishAsync<TEvent>(TEvent domainEvent)
        where TEvent : IDomainEvent
    {
        foreach (var handler in serviceProvider.GetServices<IDomainEventHandler<TEvent>>())
        {
            try
            {
                await handler.HandleAsync(domainEvent, CancellationToken.None);
            }
#pragma warning disable CA1031 // A handler failure must not fail a change that is already committed.
            catch (Exception exception)
#pragma warning restore CA1031
            {
                LogHandlerFailed(exception, handler.GetType().Name, typeof(TEvent).Name);
            }
        }
    }

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Handler {Handler} failed to handle {Event}; the committed change stands."
    )]
    private partial void LogHandlerFailed(Exception exception, string handler, string @event);
}
