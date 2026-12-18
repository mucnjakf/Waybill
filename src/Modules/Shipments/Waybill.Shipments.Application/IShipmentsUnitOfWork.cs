namespace Waybill.Shipments.Application;

/// <summary>
/// Persists the changes made to Shipments' aggregates. The integration events of their domain events
/// (<see cref="ShipmentsIntegrationEvents"/>) are stored with the change, in the same transaction, and
/// delivered once it is committed. Events of a change that is not committed are never delivered.
/// </summary>
public interface IShipmentsUnitOfWork
{
    /// <summary>Saves the pending changes together with their events, in one transaction.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
