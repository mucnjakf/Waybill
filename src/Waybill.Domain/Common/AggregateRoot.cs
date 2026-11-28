namespace Waybill.Domain.Common;

/// <summary>
/// Base type for aggregate roots. Collects the domain events raised by a change so that the
/// application layer can dispatch them once the change has been persisted.
/// </summary>
public abstract class AggregateRoot
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents;

    protected void Raise(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);

    public void ClearDomainEvents() => _domainEvents.Clear();
}
