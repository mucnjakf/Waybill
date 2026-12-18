using Waybill.Delivery.Domain;
using Waybill.SharedKernel;

namespace Waybill.Delivery.Application;

public sealed record ConfirmPickupCommand(ShipmentId ShipmentId, CourierId Courier);
