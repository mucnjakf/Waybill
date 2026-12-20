using Waybill.BuildingBlocks.Api;

namespace Waybill.Delivery.Api;

public sealed record CollectParcelsRequest(string PickupCode)
{
    internal Domain.PickupCode? ToPickupCode(RequestErrors errors) =>
        errors.Valid("pickupCode", Domain.PickupCode.Create(PickupCode));
}
