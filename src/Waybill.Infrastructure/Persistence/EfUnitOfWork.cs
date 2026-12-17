using Waybill.Application.Common;
using Waybill.Application.Common.Events;
using Waybill.Domain.Common;

namespace Waybill.Infrastructure.Persistence;

/// <summary>
/// Saves through the request's <see cref="WaybillDbContext"/> and dispatches the domain events of the
/// tracked aggregates once their change is committed.
/// </summary>
public sealed class EfUnitOfWork(WaybillDbContext dbContext, IDomainEventDispatcher dispatcher)
    : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
        if (dbContext.Database.CurrentTransaction is null)
        {
            await DispatchCommittedEventsAsync();
        }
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
        return new EfUnitOfWorkTransaction(this, dbContext, transaction);
    }

    /// <summary>
    /// Takes the events off the tracked aggregates before dispatching them, so that handlers that save
    /// again only dispatch the events they raise themselves.
    /// </summary>
    internal async Task DispatchCommittedEventsAsync()
    {
        List<IDomainEvent> domainEvents = [];
        foreach (var entry in dbContext.ChangeTracker.Entries<AggregateRoot>())
        {
            domainEvents.AddRange(entry.Entity.DomainEvents);
            entry.Entity.ClearDomainEvents();
        }

        if (domainEvents.Count > 0)
        {
            await dispatcher.DispatchAsync(domainEvents);
        }
    }
}
