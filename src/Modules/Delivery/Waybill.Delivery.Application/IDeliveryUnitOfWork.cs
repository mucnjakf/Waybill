using Waybill.BuildingBlocks.Application;

namespace Waybill.Delivery.Application;

/// <summary>
/// Persists the changes made to Delivery's aggregates. The integration events of their domain events
/// (<see cref="DeliveryIntegrationEvents"/>) are stored with the change, in the same transaction, and
/// delivered once it is committed.
/// </summary>
public interface IDeliveryUnitOfWork
{
    /// <summary>
    /// Saves the pending changes. Outside an explicit transaction this commits them together with
    /// their events; inside one, the events are stored when the transaction is committed.
    /// </summary>
    Task SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Starts an explicit transaction, for a change that combines a pickup-slot reservation or release
    /// with a saved delivery job. Disposing it without committing rolls it back.
    /// </summary>
    Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken);
}
