namespace Waybill.Application.Common;

/// <summary>An explicit database transaction started by <see cref="IUnitOfWork.BeginTransactionAsync"/>.</summary>
public interface IUnitOfWorkTransaction : IAsyncDisposable
{
    /// <summary>Saves the pending changes, commits the transaction, then dispatches the events.</summary>
    Task CommitAsync(CancellationToken cancellationToken);
}
