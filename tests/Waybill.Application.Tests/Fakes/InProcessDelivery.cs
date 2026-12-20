using Waybill.Delivery.Application;
using Waybill.Delivery.Contracts;
using Waybill.SharedKernel;
using Waybill.Shipments.Application;

namespace Waybill.Application.Tests.Fakes;

/// <summary>
/// The Delivery module's own request handlers, called directly instead of through the message bus.
/// </summary>
internal sealed class InProcessDelivery(
    FindPickupSlotHandler findPickupSlot,
    RedirectDeliveryHandler redirectDelivery,
    CancelPickupHandler cancelPickup
) : IDelivery
{
    public Task<Result<PickupSlotFound>> FindSlotAsync(
        FindPickupSlot request,
        CancellationToken cancellationToken
    ) => findPickupSlot.HandleAsync(request, cancellationToken);

    public Task<Result<DeliveryRedirected>> RedirectAsync(
        RedirectDelivery request,
        CancellationToken cancellationToken
    ) => redirectDelivery.HandleAsync(request, cancellationToken);

    public Task<Result<PickupCancelled>> CancelAsync(
        CancelPickup request,
        CancellationToken cancellationToken
    ) => cancelPickup.HandleAsync(request, cancellationToken);
}
