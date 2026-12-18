using System.Diagnostics.CodeAnalysis;
using Waybill.SharedKernel;

namespace Waybill.BuildingBlocks.Application;

/// <summary>
/// Reacts to another module's integration event. The messaging infrastructure delivers each event
/// after the change that raised it has been committed, at least once, and the events of one shipment
/// in the order they were published. A handler runs in its own scope and saves its own changes.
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
