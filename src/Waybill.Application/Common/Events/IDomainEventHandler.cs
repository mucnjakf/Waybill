using System.Diagnostics.CodeAnalysis;
using Waybill.Domain.Common;

namespace Waybill.Application.Common.Events;

/// <summary>Reacts to a committed domain event.</summary>
[SuppressMessage(
    "Naming",
    "CA1711:Identifiers should not have incorrect suffix",
    Justification = "Domain event handler is the established term; this is not a .NET event delegate."
)]
public interface IDomainEventHandler<in TEvent>
    where TEvent : IDomainEvent
{
    Task HandleAsync(TEvent domainEvent, CancellationToken cancellationToken);
}
