using Waybill.BuildingBlocks.Api;
using Waybill.Delivery.Application;
using Waybill.SharedKernel;

namespace Waybill.Delivery.Api;

public sealed record ConfirmPickupRequest(string CourierId)
{
    internal ConfirmPickupCommand? ToCommand(ShipmentId shipmentId, RequestErrors errors) =>
        errors.Valid("courierId", Domain.CourierId.Create(CourierId)) is { } courier
            ? new ConfirmPickupCommand(shipmentId, courier)
            : null;
}
