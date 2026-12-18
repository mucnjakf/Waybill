using Waybill.SharedKernel;

namespace Waybill.Shipments.Application;

/// <summary>The last step of a successful booking: the payment and the pickup are reserved.</summary>
public sealed record ConfirmShipment(ShipmentId ShipmentId);
