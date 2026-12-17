using Waybill.Domain.Common;

namespace Waybill.Application.Common.Events;

/// <summary>Delivers committed domain events to their handlers, in process and in order.</summary>
public interface IDomainEventDispatcher
{
    /// <remarks>
    /// Takes no cancellation token on purpose: the change is already committed, so its consequences
    /// must not be skipped because the client that caused it has gone away.
    /// </remarks>
    Task DispatchAsync(IReadOnlyCollection<IDomainEvent> domainEvents);
}
