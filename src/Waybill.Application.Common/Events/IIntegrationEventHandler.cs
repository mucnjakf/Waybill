using System.Diagnostics.CodeAnalysis;

namespace Waybill.Application.Common.Events;

/// <summary>
/// Reacts to an integration event. The messaging infrastructure delivers each event after the change
/// that raised it has been committed, at least once, and as a rule the events of a shipment
/// in their order. After an outage a later event can overtake an earlier one: a handler that misses
/// one throws <see cref="EarlyEventException"/>. It runs in its own scope and saves its own changes.
/// </summary>
[SuppressMessage(
    "Naming",
    "CA1711:Identifiers should not have incorrect suffix",
    Justification = "Event handler is the established term; this is not a .NET event delegate."
)]
public interface IIntegrationEventHandler<in TEvent>
    where TEvent : IIntegrationEvent
{
    Task HandleAsync(TEvent integrationEvent, CancellationToken cancellationToken);
}
