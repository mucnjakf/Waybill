using Waybill.Application.Common;
using Waybill.Application.Delivery;
using Waybill.Domain.Common;
using Waybill.Domain.Delivery;
using Waybill.Domain.Shipments;
using Waybill.Domain.Shipments.Events;

namespace Waybill.Application.Shipments;

/// <summary>
/// O4: cancels a confirmed shipment before pickup. In one transaction the shipment and its delivery
/// job are cancelled and the pickup is given back to the slot; the payment is voided after the
/// commit, by <see cref="Billing.PaymentSettlement"/> reacting to the cancellation.
/// </summary>
public sealed class CancelShipment(
    IShipmentRepository shipments,
    PickupScheduler pickupScheduler,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider
)
{
    public async Task<CommandResult<Shipment>> ExecuteAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    )
    {
        var shipment = await shipments.FindAsync(shipmentId, cancellationToken);
        if (shipment is null)
        {
            return Shipments.NotFound(shipmentId);
        }

        return shipment.Cancel(timeProvider.GetUtcNow()) switch
        {
            ShipmentCancelled => await CancelDeliveryAsync(shipment, cancellationToken),
            RuleViolation violation => violation,
        };
    }

    /// <summary>The delivery job is cancelled with the shipment, or neither is.</summary>
    private async Task<CommandResult<Shipment>> CancelDeliveryAsync(
        Shipment shipment,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        return await pickupScheduler.CancelAsync(shipment.Id, cancellationToken) switch
        {
            DeliveryJob => await CommitAsync(shipment, transaction, cancellationToken),
            RuleViolation violation => violation,
        };
    }

    private static async Task<Shipment> CommitAsync(
        Shipment shipment,
        IUnitOfWorkTransaction transaction,
        CancellationToken cancellationToken
    )
    {
        await transaction.CommitAsync(cancellationToken);
        return shipment;
    }
}
