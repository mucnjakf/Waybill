using Waybill.Delivery.Contracts;
using Waybill.SharedKernel;
using Waybill.Shipments.Domain;
using Waybill.Shipments.Domain.Events;

namespace Waybill.Shipments.Application;

/// <summary>
/// F2: changes the delivery address of a confirmed shipment before pickup. Delivery is asked first,
/// because only Delivery knows whether the parcels have been picked up: it assigns the delivery to the
/// area of the new address, in its own transaction. Then the shipment is saved with the new address.
/// </summary>
/// <remarks>
/// The two saves are not atomic. If the shipment cannot be saved after Delivery changed the area, the
/// request fails and the shipment keeps its old address until the redirect is repeated. Delivery
/// accepts the repetition, so it goes through.
/// </remarks>
public sealed class RedirectShipment(
    IShipmentRepository shipments,
    IDelivery delivery,
    IShipmentsUnitOfWork unitOfWork,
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
    /// The new address is saved only if Delivery redirected the delivery; otherwise the change made in
    /// memory is discarded with the request.
    /// </summary>
    private async Task<CommandResult<Shipment>> RedirectDeliveryAsync(
        Shipment shipment,
        CancellationToken cancellationToken
    ) =>
        await delivery.RedirectAsync(
            new RedirectDelivery(shipment.Id, shipment.Recipient.Address.PostalCode),
            cancellationToken
        ) switch
        {
            DeliveryRedirected => await SaveAsync(shipment, cancellationToken),
            RuleViolation violation => violation,
        };

    private async Task<Shipment> SaveAsync(Shipment shipment, CancellationToken cancellationToken)
    {
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return shipment;
    }
}
