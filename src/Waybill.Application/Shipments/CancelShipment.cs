using Waybill.Application.Common;
using Waybill.Delivery.Contracts;
using Waybill.Domain.Shipments;
using Waybill.Domain.Shipments.Events;
using Waybill.SharedKernel;

namespace Waybill.Application.Shipments;

/// <summary>
/// O4: cancels a confirmed shipment before pickup. Delivery is asked first, because only Delivery
/// knows whether the parcels have been picked up: it cancels the delivery job and gives the pickup back
/// to the slot, in its own transaction. Then the shipment is cancelled and saved; the payment is
/// voided after the commit, by the Billing module reacting to the cancellation.
/// </summary>
/// <remarks>
/// If the shipment cannot be saved after Delivery cancelled the pickup, the shipment stays confirmed
/// without a pickup. Nothing undoes a cancelled pickup; the booking saga (S1-08) closes that gap.
/// </remarks>
public sealed class CancelShipment(
    IShipmentRepository shipments,
    IDelivery delivery,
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
            ShipmentCancelled => await CancelPickupAsync(shipment, cancellationToken),
            RuleViolation violation => violation,
        };
    }

    /// <summary>
    /// The shipment is saved as cancelled only if Delivery cancelled its pickup; otherwise the change
    /// made in memory is discarded with the request.
    /// </summary>
    private async Task<CommandResult<Shipment>> CancelPickupAsync(
        Shipment shipment,
        CancellationToken cancellationToken
    ) =>
        await delivery.CancelAsync(new CancelPickup(shipment.Id), cancellationToken) switch
        {
            PickupCancelled => await SaveAsync(shipment, cancellationToken),
            RuleViolation violation => violation,
        };

    private async Task<Shipment> SaveAsync(Shipment shipment, CancellationToken cancellationToken)
    {
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return shipment;
    }
}
