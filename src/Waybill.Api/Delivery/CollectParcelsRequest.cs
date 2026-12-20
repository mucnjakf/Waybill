using Waybill.Api.Common;

namespace Waybill.Api.Delivery;

public sealed record CollectParcelsRequest(string PickupCode)
{
    internal Domain.Delivery.PickupCode? ToPickupCode(RequestErrors errors) =>
        errors.Valid("pickupCode", Domain.Delivery.PickupCode.Create(PickupCode));
}
