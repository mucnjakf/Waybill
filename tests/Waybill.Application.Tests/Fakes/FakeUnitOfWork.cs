using Waybill.Application.Common;

namespace Waybill.Application.Tests.Fakes;

/// <summary>
/// Records how a use case persists its change: how many times it saved outside a transaction, and
/// whether its transactions were committed or rolled back.
/// </summary>
internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int Saves { get; private set; }

    public int Commits { get; private set; }

    public int Rollbacks { get; private set; }

    public bool InTransaction { get; private set; }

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

    private sealed class Transaction(FakeUnitOfWork unitOfWork) : IUnitOfWorkTransaction
    {
        private bool _committed;

        public Task CommitAsync(CancellationToken cancellationToken)
        {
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
