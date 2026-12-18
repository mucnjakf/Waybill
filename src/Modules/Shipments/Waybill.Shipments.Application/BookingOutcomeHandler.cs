using Waybill.SharedKernel;
using Waybill.Shipments.Domain;

namespace Waybill.Shipments.Application;

/// <summary>
/// Records how the <see cref="BookingSaga"/> ended: confirms or rejects the pending shipment. The
/// confirmation is published with the change, for Tracking and Notifications.
/// </summary>
/// <remarks>
/// The messages are delivered at least once. A shipment that is no longer pending already has its
/// outcome and is left as it is.
/// </remarks>
public sealed class BookingOutcomeHandler(
    IShipmentRepository shipments,
    IShipmentsUnitOfWork unitOfWork,
    TimeProvider timeProvider
)
{
    public async Task HandleAsync(ConfirmShipment command, CancellationToken cancellationToken)
    {
        if (await PendingAsync(command.ShipmentId, cancellationToken) is { } shipment)
        {
            shipment.Confirm(timeProvider.GetUtcNow());
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task HandleAsync(RejectShipment command, CancellationToken cancellationToken)
    {
        if (await PendingAsync(command.ShipmentId, cancellationToken) is { } shipment)
        {
            shipment.Reject(command.Reason, timeProvider.GetUtcNow());
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task<Shipment?> PendingAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    )
    {
        var shipment = await shipments.FindAsync(shipmentId, cancellationToken)
            ?? throw new InvalidOperationException(
                $"Shipment {shipmentId} is being booked but does not exist."
            );
        return shipment.Status == ShipmentStatus.Pending ? shipment : null;
    }
}
