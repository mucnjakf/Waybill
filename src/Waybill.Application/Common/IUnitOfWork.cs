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
    /// <summary>Saves the pending changes together with their events, in one transaction.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
