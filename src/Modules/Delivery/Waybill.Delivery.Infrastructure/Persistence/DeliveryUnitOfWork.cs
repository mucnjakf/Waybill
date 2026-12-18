using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.Delivery.Application;
using Waybill.SharedKernel;
using Wolverine.EntityFrameworkCore;

namespace Waybill.Delivery.Infrastructure.Persistence;

/// <summary>
/// Saves through the request's <see cref="DeliveryDbContext"/> and publishes Delivery's integration
/// events (<see cref="DeliveryIntegrationEvents"/>) through the transactional outbox.
/// </summary>
internal sealed class DeliveryUnitOfWork(IDbContextOutbox<DeliveryDbContext> outbox)
    : OutboxUnitOfWork<DeliveryDbContext>(outbox),
        IDeliveryUnitOfWork
{
    protected override IIntegrationEvent? IntegrationEventOf(IDomainEvent domainEvent) =>
        DeliveryIntegrationEvents.From(domainEvent);
}
