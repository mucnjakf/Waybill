using Microsoft.EntityFrameworkCore.Storage;
using Waybill.Application.Common;

namespace Waybill.Infrastructure.Persistence;

/// <summary>A database transaction of <see cref="EfUnitOfWork"/>; disposing it uncommitted rolls it back.</summary>
internal sealed class EfUnitOfWorkTransaction(
    EfUnitOfWork unitOfWork,
    IDbContextTransaction transaction
) : IUnitOfWorkTransaction
{
    public Task CommitAsync(CancellationToken cancellationToken) =>
        unitOfWork.CommitAsync(cancellationToken);

    public ValueTask DisposeAsync() => transaction.DisposeAsync();
}
