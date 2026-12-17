namespace Waybill.ExternalSystems.Payments;

public sealed record AuthorizationRequest(Guid ShipmentId, decimal Amount, string Currency);
