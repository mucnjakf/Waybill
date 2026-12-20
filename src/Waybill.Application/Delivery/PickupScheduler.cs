using Waybill.Domain.Common;
using Waybill.Domain.Delivery;
using Waybill.Domain.Delivery.Events;

namespace Waybill.Application.Delivery;

/// <summary>
/// The booking saga's delivery step: checks and reserves a pickup slot and schedules the delivery
/// job, or cancels the job and gives the pickup back. Reservations and releases are atomic storage
/// operations, so callers run them inside the transaction that saves the rest of the change.
/// </summary>
public sealed class PickupScheduler(
    IPickupSlotRepository pickupSlots,
    IDeliveryJobRepository deliveryJobs,
    TimeProvider timeProvider
)
{
    public const string SlotFullReason = "The pickup slot is fully booked.";

    /// <returns>The slot, if it exists and serves the postal code the parcels are collected from.</returns>
    public async Task<Result<PickupSlot>> FindSlotAsync(
        PickupSlotId id,
        PostalCode pickupPostalCode,
        CancellationToken cancellationToken
    )
    {
        var pickupSlot = await pickupSlots.FindAsync(id, cancellationToken);
        if (pickupSlot is null)
        {
            return new RuleViolation($"Pickup slot {id} does not exist.");
        }

        return pickupSlot.Area == DeliveryArea.For(pickupPostalCode)
            ? pickupSlot
            : new RuleViolation($"Pickup slot {id} does not serve postal code {pickupPostalCode}.");
    }

    /// <returns>The scheduled delivery job, or a <see cref="RuleViolation"/> if the slot is full.</returns>
    public async Task<Result<DeliveryJob>> ScheduleAsync(
        ShipmentId shipmentId,
        TrackingNumber trackingNumber,
        PickupSlot pickupSlot,
        LockerId? lockerId,
        CancellationToken cancellationToken
    ) =>
        await pickupSlots.TryReserveAsync(pickupSlot.Id, cancellationToken) switch
        {
            SlotReserved reserved => Schedule(
                shipmentId,
                trackingNumber,
                pickupSlot,
                lockerId,
                reserved
            ),
            SlotFull => new RuleViolation(SlotFullReason),
        };

    /// <returns>
    /// The cancelled delivery job, or a <see cref="RuleViolation"/> if the parcels have already been
    /// picked up; the pickup is given back to the slot only on success.
    /// </returns>
    public async Task<Result<DeliveryJob>> CancelAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    )
    {
        var deliveryJob = await deliveryJobs.FindByShipmentAsync(shipmentId, cancellationToken)
            ?? throw new InvalidOperationException(
                $"Confirmed shipment {shipmentId} has no delivery job."
            );
        return deliveryJob.Cancel(timeProvider.GetUtcNow()) switch
        {
            DeliveryCancelled => await ReleaseAsync(deliveryJob, cancellationToken),
            RuleViolation violation => violation,
        };
    }

    private DeliveryJob Schedule(
        ShipmentId shipmentId,
        TrackingNumber trackingNumber,
        PickupSlot pickupSlot,
        LockerId? lockerId,
        SlotReserved reserved
    )
    {
        var deliveryJob = DeliveryJob.Schedule(
            shipmentId,
            trackingNumber,
            pickupSlot,
            CourierId.For(pickupSlot.Area, reserved.Sequence),
            timeProvider.GetUtcNow(),
            lockerId
        );
        deliveryJobs.Add(deliveryJob);
        return deliveryJob;
    }

    private async Task<DeliveryJob> ReleaseAsync(
        DeliveryJob deliveryJob,
        CancellationToken cancellationToken
    )
    {
        await pickupSlots.ReleaseAsync(deliveryJob.PickupSlotId, cancellationToken);
        return deliveryJob;
    }
}
