using Waybill.BuildingBlocks.Api;
using Waybill.Delivery.Application;
using Waybill.SharedKernel;

namespace Waybill.Delivery.Api;

/// <param name="Outcome">Whether the parcels were handed over.</param>
/// <param name="ReceivedBy">Required when the attempt delivered the parcels.</param>
/// <param name="Reason">Required when the attempt failed.</param>
public sealed record RecordAttemptRequest(AttemptResult Outcome, string? ReceivedBy, string? Reason)
{
    /// <remarks>
    /// Each arm builds the command itself. A union is a value type: a nullable case converted to it
    /// becomes a union holding nothing, which no switch can match.
    /// </remarks>
    internal RecordDeliveryAttemptCommand? ToCommand(ShipmentId shipmentId, RequestErrors errors) =>
        Outcome switch
        {
            AttemptResult.Delivered => errors.Text("receivedBy", ReceivedBy ?? "") is { } receivedBy
                ? new RecordDeliveryAttemptCommand(shipmentId, new SuccessfulAttempt(receivedBy))
                : null,
            AttemptResult.Failed => errors.Text("reason", Reason ?? "") is { } reason
                ? new RecordDeliveryAttemptCommand(shipmentId, new FailedAttempt(reason))
                : null,
            AttemptResult.PlacedInLocker => new RecordDeliveryAttemptCommand(
                shipmentId,
                new LockerPlacement()
            ),
        };
}
