using Waybill.Application.Common;
using Waybill.Application.Delivery;
using Waybill.Domain.Common;
using Waybill.Domain.Delivery;
using Waybill.Domain.Shipments;
using Waybill.Domain.Shipments.Events;

namespace Waybill.Application.Shipments;

/// <summary>
/// F2: changes the delivery address of a confirmed shipment before pickup. The shipment gets the new
/// address and its delivery job the area of that address, in one transaction.
/// </summary>
public sealed class RedirectShipment(
    IShipmentRepository shipments,
    PickupScheduler pickupScheduler,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider
)
{
    public async Task<CommandResult<Shipment>> ExecuteAsync(
        ShipmentId shipmentId,
        Address address,
        CancellationToken cancellationToken
    )
    {
        var shipment = await shipments.FindAsync(shipmentId, cancellationToken);
        if (shipment is null)
        {
            return Shipments.NotFound(shipmentId);
        }

        return shipment.Redirect(address, timeProvider.GetUtcNow()) switch
        {
            ShipmentRedirected => await RedirectDeliveryAsync(shipment, cancellationToken),
            RuleViolation violation => violation,
        };
    }

    /// <summary>
    /// The new address is saved only if the delivery job could be redirected; otherwise the change made
    /// in memory is discarded with the request.
    /// </summary>
    private async Task<CommandResult<Shipment>> RedirectDeliveryAsync(
        Shipment shipment,
        CancellationToken cancellationToken
    ) =>
        await pickupScheduler.RedirectAsync(
            shipment.Id,
            shipment.Recipient.Address.PostalCode,
            cancellationToken
        ) switch
        {
            DeliveryJob => await SaveAsync(shipment, cancellationToken),
            RuleViolation violation => violation,
        };

    private async Task<Shipment> SaveAsync(Shipment shipment, CancellationToken cancellationToken)
    {
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return shipment;
    }
}
