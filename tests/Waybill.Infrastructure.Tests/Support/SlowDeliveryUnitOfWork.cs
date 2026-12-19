using Waybill.BuildingBlocks.Application;
using Waybill.Delivery.Application;
using Waybill.Delivery.Infrastructure.Persistence;

namespace Waybill.Infrastructure.Tests.Support;

/// <summary>Delivery's unit of work on a database that answers when <see cref="SlowDelivery"/> says.</summary>
internal sealed class SlowDeliveryUnitOfWork(DeliveryUnitOfWork inner, SlowDelivery slow)
    : IDeliveryUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        inner.SaveChangesAsync(cancellationToken);

    public async Task<IUnitOfWorkTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken
    )
    {
        await slow.Ready.WaitAsync(cancellationToken);
        return await inner.BeginTransactionAsync(cancellationToken);
    }
}
