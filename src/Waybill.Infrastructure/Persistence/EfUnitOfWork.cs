using Waybill.Application.Common;
using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.SharedKernel;
using Wolverine.EntityFrameworkCore;

namespace Waybill.Infrastructure.Persistence;

/// <summary>
/// Saves through the request's <see cref="WaybillDbContext"/> and publishes the integration events of
/// Shipments, the context not yet extracted (<see cref="IntegrationEvents"/>), through the
/// transactional outbox.
/// </summary>
public sealed class EfUnitOfWork(IDbContextOutbox<WaybillDbContext> outbox)
    : OutboxUnitOfWork<WaybillDbContext>(outbox),
        IUnitOfWork
{
    protected override IIntegrationEvent? IntegrationEventOf(IDomainEvent domainEvent) =>
        IntegrationEvents.From(domainEvent);
}
