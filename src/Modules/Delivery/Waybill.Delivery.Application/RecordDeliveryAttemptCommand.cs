using Waybill.SharedKernel;

namespace Waybill.Delivery.Application;

public sealed record RecordDeliveryAttemptCommand(ShipmentId ShipmentId, AttemptOutcome Outcome);
