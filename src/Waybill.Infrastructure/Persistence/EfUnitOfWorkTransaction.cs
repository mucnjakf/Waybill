using Microsoft.EntityFrameworkCore.Storage;
using Waybill.Application.Common;

namespace Waybill.Infrastructure.Persistence;

/// <summary>A database transaction of <see cref="EfUnitOfWork"/>; disposing it uncommitted rolls it back.</summary>
internal sealed class EfUnitOfWorkTransaction(
    EfUnitOfWork unitOfWork,
    WaybillDbContext dbContext,
    IDbContextTransaction transaction
) : IUnitOfWorkTransaction
{
    public async Task CommitAsync(CancellationToken cancellationToken)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        // Ends the transaction before dispatching, so that the handlers' own saves commit and dispatch.
        await transaction.DisposeAsync();
        await unitOfWork.DispatchCommittedEventsAsync();
    }

    public ValueTask DisposeAsync() => transaction.DisposeAsync();
}
