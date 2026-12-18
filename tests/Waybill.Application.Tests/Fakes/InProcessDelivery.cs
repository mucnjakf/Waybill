using Waybill.Application.Shipments;
using Waybill.Delivery.Application;
using Waybill.Delivery.Contracts;
using Waybill.SharedKernel;

namespace Waybill.Application.Tests.Fakes;

/// <summary>
/// The Delivery module's own request handlers, called directly instead of through the message bus.
/// </summary>
internal sealed class InProcessDelivery(
    FindPickupSlotHandler findPickupSlot,
    SchedulePickupHandler schedulePickup,
    CancelPickupHandler cancelPickup
) : IDelivery
{
    public Task<Result<PickupSlotFound>> FindSlotAsync(
        FindPickupSlot request,
        CancellationToken cancellationToken
    ) => findPickupSlot.HandleAsync(request, cancellationToken);

    public Task<Result<PickupScheduled>> ScheduleAsync(
        SchedulePickup request,
        CancellationToken cancellationToken
    ) => schedulePickup.HandleAsync(request, cancellationToken);

    public Task<Result<PickupCancelled>> CancelAsync(
        CancelPickup request,
        CancellationToken cancellationToken
    ) => cancelPickup.HandleAsync(request, cancellationToken);
}
