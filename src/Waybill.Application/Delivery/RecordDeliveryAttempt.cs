using Waybill.Application.Common;
using Waybill.Domain.Common;
using Waybill.Domain.Delivery;
using Waybill.Domain.Delivery.Events;

namespace Waybill.Application.Delivery;

/// <summary>O10: a courier tried to deliver the parcels of a shipment.</summary>
public sealed class RecordDeliveryAttempt(
    IDeliveryJobRepository deliveryJobs,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider
)
{
    public async Task<CommandResult<DeliveryJob>> ExecuteAsync(
        RecordDeliveryAttemptCommand command,
        CancellationToken cancellationToken
    )
    {
        var deliveryJob = await deliveryJobs.FindByShipmentAsync(
            command.ShipmentId,
            cancellationToken
        );
        if (deliveryJob is null)
        {
            return DeliveryJobs.NotFound(command.ShipmentId);
        }

        if (Record(deliveryJob, command.Outcome, timeProvider.GetUtcNow()) is { } violation)
        {
            return violation;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return deliveryJob;
    }

    /// <returns>The rule violation if the attempt cannot be recorded; otherwise <see langword="null"/>.</returns>
    private static RuleViolation? Record(
        DeliveryJob deliveryJob,
        AttemptOutcome outcome,
        DateTimeOffset now
    ) =>
        outcome switch
        {
            SuccessfulAttempt successful => deliveryJob.RecordDelivery(
                successful.ReceivedBy,
                now
            ) switch
            {
                ParcelDelivered => null,
                RuleViolation violation => violation,
            },
            LockerPlacement => deliveryJob.PlaceInLocker(PickupCode.New(), now) switch
            {
                ParcelPlacedInLocker => null,
                RuleViolation violation => violation,
            },
            FailedAttempt failed => deliveryJob.RecordFailedAttempt(failed.Reason, now) switch
            {
                DeliveryAttemptFailed => null,
                RuleViolation violation => violation,
            },
        };
}
