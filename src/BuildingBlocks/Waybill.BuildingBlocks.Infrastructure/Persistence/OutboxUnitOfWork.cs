using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Waybill.BuildingBlocks.Application;
using Waybill.SharedKernel;
using Wolverine.EntityFrameworkCore;

namespace Waybill.BuildingBlocks.Infrastructure.Persistence;

/// <summary>
/// Saves through a module's database context and publishes the integration events of the tracked
/// aggregates' domain events through the transactional outbox: the events are stored in the
/// transaction of the change and delivered once it is committed. Each module decides which of its
/// domain events it publishes, and as which integration event (<see cref="IntegrationEventOf"/>).
/// </summary>
public abstract class OutboxUnitOfWork<TContext>(IDbContextOutbox<TContext> outbox)
    where TContext : DbContext
{
    /// <summary>The explicit transaction this unit of work started last, if any.</summary>
    private IDbContextTransaction? _explicitTransaction;

    private TContext DbContext => outbox.DbContext;

    /// <summary>
    /// Whether that transaction is still open. The outbox opens one of its own as soon as a message is
    /// added to it; the next save has to commit that one.
    /// </summary>
    private bool InExplicitTransaction =>
        _explicitTransaction is not null
        && DbContext.Database.CurrentTransaction == _explicitTransaction;

    /// <summary>
    /// Saves the pending changes. Outside an explicit transaction this commits them together with
    /// their events; inside one, the events are stored when the transaction is committed.
    /// </summary>
    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        if (!InExplicitTransaction)
        {
            await CommitAsync(cancellationToken);
            return;
        }

        // Inside an explicit transaction the events stay on the aggregates until it is committed.
        await DbContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Starts an explicit transaction, for a change that combines atomic storage operations with
    /// saved aggregates. Disposing it without committing rolls it back.
    /// </summary>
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

        _explicitTransaction = await DbContext.Database.BeginTransactionAsync(cancellationToken);
        return new OutboxUnitOfWorkTransaction<TContext>(this, _explicitTransaction);
    }

    /// <returns>
    /// The integration event another module consumes for this domain event, or <see langword="null"/>
    /// if the event stays inside the module.
    /// </returns>
    protected abstract IIntegrationEvent? IntegrationEventOf(IDomainEvent domainEvent);

    /// <summary>
    /// Takes the domain events off the tracked aggregates, stores their integration events in the
    /// outbox, saves the changes and commits the transaction, which the outbox opens if none is open;
    /// then hands the events over for delivery.
    /// </summary>
    internal async Task CommitAsync(CancellationToken cancellationToken)
    {
        foreach (var domainEvent in TakeDomainEvents())
        {
            if (IntegrationEventOf(domainEvent) is { } integrationEvent)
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
