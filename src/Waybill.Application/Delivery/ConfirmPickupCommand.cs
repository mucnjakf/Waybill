using Waybill.Domain.Delivery;
using Waybill.SharedKernel;

namespace Waybill.Application.Delivery;

public sealed record ConfirmPickupCommand(ShipmentId ShipmentId, CourierId Courier);
