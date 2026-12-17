namespace Waybill.Application.Common;

/// <summary>
/// Persists the changes made to the aggregates loaded or added through the repositories.
/// </summary>
/// <remarks>
/// Once a change is committed, the domain events raised by the changed aggregates are dispatched
/// synchronously through <see cref="Events.IDomainEventDispatcher"/>. Events of a change that is not
/// committed are never dispatched.
/// </remarks>
public interface IUnitOfWork
{
    /// <summary>
    /// Saves the pending changes. Outside an explicit transaction this commits them and dispatches
    /// their events; inside one, both happen when the transaction is committed.
    /// </summary>
    Task SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Starts an explicit transaction, for a change that combines atomic storage operations, such as
    /// a pickup-slot reservation, with saved aggregates. Disposing it without committing rolls it back.
    /// </summary>
    Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken);
}
