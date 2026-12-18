using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Waybill.BuildingBlocks.Application;

namespace Waybill.BuildingBlocks.Infrastructure.Persistence;

/// <summary>
/// A database transaction of an <see cref="OutboxUnitOfWork{TContext}"/>; disposing it uncommitted
/// rolls it back.
/// </summary>
internal sealed class OutboxUnitOfWorkTransaction<TContext>(
    OutboxUnitOfWork<TContext> unitOfWork,
    IDbContextTransaction transaction
) : IUnitOfWorkTransaction
    where TContext : DbContext
{
    public Task CommitAsync(CancellationToken cancellationToken) =>
        unitOfWork.CommitAsync(cancellationToken);

    public ValueTask DisposeAsync() => transaction.DisposeAsync();
}
