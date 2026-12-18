using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.SharedKernel;
using Waybill.Shipments.Application;
using Wolverine.EntityFrameworkCore;

namespace Waybill.Shipments.Infrastructure.Persistence;

/// <summary>
/// Saves through the request's <see cref="ShipmentsDbContext"/> and publishes Shipments' integration
/// events (<see cref="ShipmentsIntegrationEvents"/>) through the transactional outbox.
/// </summary>
internal sealed class ShipmentsUnitOfWork(IDbContextOutbox<ShipmentsDbContext> outbox)
    : OutboxUnitOfWork<ShipmentsDbContext>(outbox),
        IShipmentsUnitOfWork
{
    protected override IIntegrationEvent? IntegrationEventOf(IDomainEvent domainEvent) =>
        ShipmentsIntegrationEvents.From(domainEvent);
}
