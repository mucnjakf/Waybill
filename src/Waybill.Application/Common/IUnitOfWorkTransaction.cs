namespace Waybill.Application.Common;

/// <summary>An explicit database transaction started by <see cref="IUnitOfWork.BeginTransactionAsync"/>.</summary>
public interface IUnitOfWorkTransaction : IAsyncDisposable
{
    /// <summary>Saves the pending changes and their events, then commits the transaction.</summary>
    Task CommitAsync(CancellationToken cancellationToken);
}
