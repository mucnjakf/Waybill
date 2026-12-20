using Waybill.BuildingBlocks.Application;
using Waybill.Delivery.Contracts;
using Waybill.SharedKernel;
using Waybill.Shipments.Domain;

namespace Waybill.Shipments.Application;

/// <summary>Keeps the shipment's status in step with the physical delivery.</summary>
public sealed class ShipmentProgress(IShipmentRepository shipments, IShipmentsUnitOfWork unitOfWork)
    : IIntegrationEventHandler<ParcelPickedUp>,
        IIntegrationEventHandler<ParcelDelivered>,
        IIntegrationEventHandler<ParcelCollected>
{
    public async Task HandleAsync(
        ParcelPickedUp integrationEvent,
        CancellationToken cancellationToken
    )
    {
        var shipment = await ExistingAsync(integrationEvent.ShipmentId, cancellationToken);
        shipment.MarkPickedUp(integrationEvent.OccurredAt);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task HandleAsync(
        ParcelDelivered integrationEvent,
        CancellationToken cancellationToken
    )
    {
        var shipment = await ExistingAsync(integrationEvent.ShipmentId, cancellationToken);
        shipment.MarkDelivered(integrationEvent.OccurredAt);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task HandleAsync(
        ParcelCollected integrationEvent,
        CancellationToken cancellationToken
    )
    {
        var shipment = await ExistingAsync(integrationEvent.ShipmentId, cancellationToken);
        shipment.MarkDelivered(integrationEvent.OccurredAt);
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
