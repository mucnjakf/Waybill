namespace Waybill.BuildingBlocks.Application;

/// <summary>
/// An explicit database transaction started by a unit of work, for a change that combines atomic
/// storage operations with saved aggregates. Disposing it without committing rolls it back.
/// </summary>
public interface IUnitOfWorkTransaction : IAsyncDisposable
{
    /// <summary>Saves the pending changes and their events, then commits the transaction.</summary>
    Task CommitAsync(CancellationToken cancellationToken);
}
