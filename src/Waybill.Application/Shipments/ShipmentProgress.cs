using Waybill.Application.Common;
using Waybill.Application.Common.Events;
using Waybill.Domain.Common;
using Waybill.Domain.Delivery.Events;
using Waybill.Domain.Shipments;

namespace Waybill.Application.Shipments;

/// <summary>Keeps the shipment's status in step with the physical delivery.</summary>
public sealed class ShipmentProgress(IShipmentRepository shipments, IUnitOfWork unitOfWork)
    : IDomainEventHandler<ParcelPickedUp>,
        IDomainEventHandler<ParcelDelivered>,
        IDomainEventHandler<ParcelCollected>
{
    public async Task HandleAsync(ParcelPickedUp domainEvent, CancellationToken cancellationToken)
    {
        var shipment = await ExistingAsync(domainEvent.ShipmentId, cancellationToken);
        shipment.MarkPickedUp(domainEvent.OccurredAt);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task HandleAsync(ParcelDelivered domainEvent, CancellationToken cancellationToken)
    {
        var shipment = await ExistingAsync(domainEvent.ShipmentId, cancellationToken);
        shipment.MarkDelivered(domainEvent.OccurredAt);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task HandleAsync(ParcelCollected domainEvent, CancellationToken cancellationToken)
    {
        var shipment = await ExistingAsync(domainEvent.ShipmentId, cancellationToken);
        shipment.MarkDelivered(domainEvent.OccurredAt);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<Shipment> ExistingAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    ) =>
        await shipments.FindAsync(shipmentId, cancellationToken)
        ?? throw new InvalidOperationException(
            $"Delivery event for shipment {shipmentId}, which does not exist."
        );
}
