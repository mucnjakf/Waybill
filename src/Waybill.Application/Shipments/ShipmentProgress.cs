using Waybill.Application.Common;
using Waybill.BuildingBlocks.Application;
using Waybill.Delivery.Contracts;
using Waybill.Domain.Shipments;
using Waybill.SharedKernel;

namespace Waybill.Application.Shipments;

/// <summary>Keeps the shipment's status in step with the physical delivery.</summary>
public sealed class ShipmentProgress(IShipmentRepository shipments, IUnitOfWork unitOfWork)
    : IIntegrationEventHandler<ParcelPickedUp>,
        IIntegrationEventHandler<ParcelDelivered>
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

    private async Task<Shipment> ExistingAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    ) =>
        await shipments.FindAsync(shipmentId, cancellationToken)
        ?? throw new InvalidOperationException(
            $"Delivery event for shipment {shipmentId}, which does not exist."
        );
}
