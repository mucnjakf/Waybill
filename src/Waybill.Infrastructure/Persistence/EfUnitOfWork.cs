using Waybill.Application.Common;
using Waybill.Application.Common.Events;
using Waybill.Domain.Common;
using Wolverine.EntityFrameworkCore;

namespace Waybill.Infrastructure.Persistence;

/// <summary>
/// Saves through the request's <see cref="WaybillDbContext"/>, stores the integration events of the
/// change in the outbox with it (<see cref="IntegrationEvents"/>), and dispatches the domain events
/// of the tracked aggregates once the change is committed.
/// </summary>
public sealed class EfUnitOfWork(
    WaybillDbContext dbContext,
    IDbContextOutbox<WaybillDbContext> outbox,
    IDomainEventDispatcher dispatcher
) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        if (dbContext.Database.CurrentTransaction is null)
        {
            await CommitAsync(cancellationToken);
            return;
        }

        // Inside a transaction the events stay on the aggregates until it is committed.
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IUnitOfWorkTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken
    )
    {
        if (dbContext.Database.CurrentTransaction is not null)
        {
            throw new InvalidOperationException(
                "A transaction is already open in this unit of work."
            );
        }

        var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        return new EfUnitOfWorkTransaction(this, transaction);
    }

    /// <summary>
    /// Takes the events off the tracked aggregates first, so that handlers that save again only
    /// dispatch the events they raise themselves. Then commits the change, with its integration events,
    /// in the open transaction or in one of the outbox, and dispatches the events.
    /// </summary>
    internal async Task CommitAsync(CancellationToken cancellationToken)
    {
        List<IDomainEvent> domainEvents = [];
        foreach (var entry in dbContext.ChangeTracker.Entries<AggregateRoot>())
        {
            domainEvents.AddRange(entry.Entity.DomainEvents);
            entry.Entity.ClearDomainEvents();
        }

        foreach (var domainEvent in domainEvents)
        {
            if (IntegrationEvents.From(domainEvent) is { } integrationEvent)
            {
                await outbox.PublishAsync(integrationEvent);
            }
        }

        await outbox.SaveChangesAndFlushMessagesAsync(cancellationToken);
        if (domainEvents.Count > 0)
        {
            await dispatcher.DispatchAsync(domainEvents);
        }
    }
}
