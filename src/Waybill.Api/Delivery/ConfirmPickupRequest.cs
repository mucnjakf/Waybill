using Waybill.Application.Delivery;
using Waybill.BuildingBlocks.Api;
using Waybill.SharedKernel;

namespace Waybill.Api.Delivery;

public sealed record ConfirmPickupRequest(string CourierId)
{
    internal ConfirmPickupCommand? ToCommand(ShipmentId shipmentId, RequestErrors errors) =>
        errors.Valid("courierId", Domain.Delivery.CourierId.Create(CourierId)) is { } courier
            ? new ConfirmPickupCommand(shipmentId, courier)
            : null;
}
