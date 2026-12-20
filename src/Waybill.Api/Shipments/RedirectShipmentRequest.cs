using Waybill.Api.Common;
using Waybill.Domain.Common;

namespace Waybill.Api.Shipments;

public sealed record RedirectShipmentRequest(AddressDto Address)
{
    internal Address? ToAddress(RequestErrors errors) => Address.ToAddress("address", errors);
}
