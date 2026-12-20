using Waybill.BuildingBlocks.Api;
using Waybill.SharedKernel;

namespace Waybill.Shipments.Api;

public sealed record RedirectShipmentRequest(AddressDto Address)
{
    internal Address? ToAddress(RequestErrors errors) => Address.ToAddress("address", errors);
}
