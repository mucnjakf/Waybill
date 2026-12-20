using Waybill.Domain.Delivery;

namespace Waybill.Api.Delivery;

public sealed record DeliveryJobResponse(
    Guid Id,
    Guid ShipmentId,
    string TrackingNumber,
    DeliveryStatus Status,
    Guid PickupSlotId,
    int? DeliveryArea,
    string AssignedCourier,
    string? PickedUpBy,
    DateTimeOffset? PickedUpAt,
    DateTimeOffset? DeliveredAt,
    IReadOnlyList<DeliveryAttemptResponse> Attempts
)
{
    public static DeliveryJobResponse From(DeliveryJob job) =>
        new(
            job.Id.Value,
            job.ShipmentId.Value,
            job.TrackingNumber.Value,
            job.Status,
            job.PickupSlotId.Value,
            job.DeliveryArea?.Value,
            job.AssignedCourier.Value,
            job.PickedUpBy?.Value,
            job.PickedUpAt,
            job.DeliveredAt,
            [.. job.Attempts.Select(DeliveryAttemptResponse.From)]
        );
}
