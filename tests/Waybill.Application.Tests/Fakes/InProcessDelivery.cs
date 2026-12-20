using Waybill.Delivery.Application;
using Waybill.Delivery.Contracts;
using Waybill.Delivery.Domain;
using Waybill.SharedKernel;
using Waybill.Shipments.Application;

namespace Waybill.Application.Tests.Fakes;

/// <summary>Delivery's own application code, called directly instead of through the network.</summary>
internal sealed class InProcessDelivery(
    PickupScheduler pickupScheduler,
    RedirectDeliveryHandler redirectDelivery,
    CancelPickupHandler cancelPickup,
    TimeProvider timeProvider
) : IDelivery
{
    public async Task<Result<PickupSlotId>> FindSlotAsync(
        PickupSlotId id,
        PostalCode pickupPostalCode,
        CancellationToken cancellationToken
    ) =>
        await pickupScheduler.FindSlotAsync(id, pickupPostalCode, cancellationToken) switch
        {
            PickupSlot pickupSlot => pickupSlot.Id,
            RuleViolation violation => violation,
        };

    public async Task<Result<ShipmentId>> RedirectAsync(
        ShipmentId shipmentId,
        PostalCode deliveryPostalCode,
        CancellationToken cancellationToken
    )
    {
        var answer = await redirectDelivery.HandleAsync(
            new RedirectDelivery(shipmentId, deliveryPostalCode, timeProvider.GetUtcNow()),
            cancellationToken
        );
        return answer.RefusalReason is { } reason ? new RuleViolation(reason) : shipmentId;
    }

    public async Task<Result<ShipmentId>> CancelPickupAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    )
    {
        var answer = await cancelPickup.HandleAsync(
            new CancelPickup(shipmentId, timeProvider.GetUtcNow()),
            cancellationToken
        );
        return answer.RefusalReason is { } reason ? new RuleViolation(reason) : shipmentId;
    }
}
