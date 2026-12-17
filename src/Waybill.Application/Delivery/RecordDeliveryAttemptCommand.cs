using Waybill.Domain.Common;

namespace Waybill.Application.Delivery;

public sealed record RecordDeliveryAttemptCommand(ShipmentId ShipmentId, AttemptOutcome Outcome);
