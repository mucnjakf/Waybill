using Waybill.BuildingBlocks.Application;
using Waybill.Delivery.Application;

namespace Waybill.Application.Tests.Fakes;

/// <summary>
/// Records how Delivery persists its change: how many times it saved outside a transaction, and
/// whether its transactions were committed or rolled back.
/// </summary>
internal sealed class FakeDeliveryUnitOfWork : IDeliveryUnitOfWork
{
    public int Saves { get; private set; }

    public int Commits { get; private set; }

    public int Rollbacks { get; private set; }

    /// <summary>When set, the next commit throws it, as a database that fails at the commit would.</summary>
    public Exception? NextCommitFailure { get; set; }

    public bool InTransaction { get; private set; }

    /// <summary>Forgets what was saved so far, so a test counts only what happens after.</summary>
    public void Forget() => (Saves, Commits, Rollbacks) = (0, 0, 0);

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        if (!InTransaction)
        {
            Saves++;
        }

        return Task.CompletedTask;
    }

    public Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken)
    {
        if (InTransaction)
        {
            throw new InvalidOperationException("A transaction is already open.");
        }

        InTransaction = true;
        return Task.FromResult<IUnitOfWorkTransaction>(new Transaction(this));
    }

    private sealed class Transaction(FakeDeliveryUnitOfWork unitOfWork) : IUnitOfWorkTransaction
    {
        private bool _committed;

        public Task CommitAsync(CancellationToken cancellationToken)
        {
            if (unitOfWork.NextCommitFailure is { } failure)
            {
                unitOfWork.NextCommitFailure = null;
                return Task.FromException(failure);
            }

            _committed = true;
            unitOfWork.Commits++;
            return Task.CompletedTask;
        }

        public ValueTask DisposeAsync()
        {
            if (!_committed)
            {
                unitOfWork.Rollbacks++;
            }

            unitOfWork.InTransaction = false;
            return ValueTask.CompletedTask;
        }
    }
}
