using Waybill.Delivery.Contracts;
using Waybill.SharedKernel;
using Waybill.Shipments.Application;
using Wolverine;

namespace Waybill.Shipments.Infrastructure.Modules;

/// <summary>
/// Sends Shipments' pickup and redirect requests to the Delivery module over the in-process message
/// bus. Wolverine runs Delivery's handlers inline and returns their answers; no other reference to
/// Delivery is needed.
/// </summary>
internal sealed class DeliveryRequests(IMessageBus bus) : IDelivery
{
    public Task<Result<PickupSlotFound>> FindSlotAsync(
        FindPickupSlot request,
        CancellationToken cancellationToken
    ) => bus.InvokeAsync<Result<PickupSlotFound>>(request, cancellationToken);

    public Task<Result<DeliveryRedirected>> RedirectAsync(
        RedirectDelivery request,
        CancellationToken cancellationToken
    ) => bus.InvokeAsync<Result<DeliveryRedirected>>(request, cancellationToken);

    public Task<Result<PickupCancelled>> CancelAsync(
        CancelPickup request,
        CancellationToken cancellationToken
    ) => bus.InvokeAsync<Result<PickupCancelled>>(request, cancellationToken);
}
