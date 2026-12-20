using Waybill.Delivery.Contracts;
using Waybill.Delivery.Domain;
using Waybill.Delivery.Domain.Events;
using Waybill.SharedKernel;

namespace Waybill.Delivery.Application;

/// <summary>
/// Delivery's part of a booking and a cancellation: checks and reserves a pickup slot and schedules
/// the delivery job, or cancels the job and gives the pickup back. Reservations and releases are
/// atomic storage operations, so the request handlers run them inside the transaction that saves the
/// delivery job.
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
        PostalCode? deliveryPostalCode,
        CancellationToken cancellationToken
    ) =>
        await pickupSlots.TryReserveAsync(pickupSlot.Id, cancellationToken) switch
        {
            SlotReserved reserved => Schedule(
                shipmentId,
                trackingNumber,
                pickupSlot,
                deliveryPostalCode is null ? null : DeliveryArea.For(deliveryPostalCode),
                reserved
            ),
            SlotFull => new RuleViolation(SlotFullReason),
        };

    /// <returns>
    /// The cancelled delivery job, or a <see cref="RuleViolation"/> if the parcels have already been
    /// picked up. The pickup is given back to the slot once: a delivery that is already cancelled is
    /// returned as it is.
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
        if (deliveryJob.Status == DeliveryStatus.Cancelled)
        {
            return deliveryJob;
        }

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
        DeliveryArea? deliveryArea,
        SlotReserved reserved
    )
    {
        var deliveryJob = DeliveryJob.Schedule(
            shipmentId,
            trackingNumber,
            pickupSlot,
            deliveryArea,
            CourierId.For(pickupSlot.Area, reserved.Sequence),
            timeProvider.GetUtcNow()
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
