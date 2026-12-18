using Waybill.SharedKernel;

namespace Waybill.Shipments.Application;

/// <summary>The last step of a booking that cannot go ahead, with the reason for the customer.</summary>
public sealed record RejectShipment(ShipmentId ShipmentId, string Reason);
