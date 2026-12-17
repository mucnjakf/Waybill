using Waybill.Domain.Common;
using Waybill.Domain.Delivery;

namespace Waybill.Application.Delivery;

public sealed record ConfirmPickupCommand(ShipmentId ShipmentId, CourierId Courier);
