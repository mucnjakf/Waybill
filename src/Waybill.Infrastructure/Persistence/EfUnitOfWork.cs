using Waybill.Application.Common;
using Waybill.SharedKernel;
using Wolverine.EntityFrameworkCore;

namespace Waybill.Infrastructure.Persistence;

/// <summary>
/// Saves through the request's <see cref="WaybillDbContext"/> and publishes the integration events of
/// the tracked aggregates' domain events (<see cref="IntegrationEvents"/>) through the transactional
/// outbox: the events are stored in the transaction of the change and delivered once it is committed.
/// </summary>
public sealed class EfUnitOfWork(IDbContextOutbox<WaybillDbContext> outbox) : IUnitOfWork
{
    private WaybillDbContext DbContext => outbox.DbContext;

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        if (DbContext.Database.CurrentTransaction is null)
        {
            await CommitAsync(cancellationToken);
            return;
        }

        // Inside an explicit transaction the events stay on the aggregates until it is committed.
        await DbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IUnitOfWorkTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken
    )
    {
        if (DbContext.Database.CurrentTransaction is not null)
        {
            throw new InvalidOperationException(
                "A transaction is already open in this unit of work."
            );
        }

        var transaction = await DbContext.Database.BeginTransactionAsync(cancellationToken);
        return new EfUnitOfWorkTransaction(this, transaction);
    }

    /// <summary>
    /// Takes the domain events off the tracked aggregates, stores their integration events in the
    /// outbox, saves the changes and commits the transaction, which the outbox opens if none is open;
    /// then hands the events over for delivery.
    /// </summary>
    internal async Task CommitAsync(CancellationToken cancellationToken)
    {
        foreach (var domainEvent in TakeDomainEvents())
        {
            if (IntegrationEvents.From(domainEvent) is { } integrationEvent)
            {
                await outbox.PublishAsync(integrationEvent);
            }
        }

        await outbox.SaveChangesAndFlushMessagesAsync(cancellationToken);
    }

    private List<IDomainEvent> TakeDomainEvents()
    {
        List<IDomainEvent> domainEvents = [];
        foreach (var entry in DbContext.ChangeTracker.Entries<AggregateRoot>())
        {
            domainEvents.AddRange(entry.Entity.DomainEvents);
            entry.Entity.ClearDomainEvents();
        }

        return domainEvents;
    }
}
