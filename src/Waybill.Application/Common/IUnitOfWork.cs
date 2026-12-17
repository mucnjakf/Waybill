namespace Waybill.Application.Common;

/// <summary>
/// Persists the changes made to the aggregates loaded or added through the repositories.
/// </summary>
/// <remarks>
/// The domain events raised by the changed aggregates are stored with the change, in the same
/// transaction, and delivered to their handlers once it is committed (a transactional outbox). Events
/// of a change that is not committed are never delivered.
/// </remarks>
public interface IUnitOfWork
{
    /// <summary>
    /// Saves the pending changes. Outside an explicit transaction this commits them together with
    /// their events; inside one, the events are stored when the transaction is committed.
    /// </summary>
    Task SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Starts an explicit transaction, for a change that combines atomic storage operations, such as
    /// a pickup-slot reservation, with saved aggregates. Disposing it without committing rolls it back.
    /// </summary>
    Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken);
}
