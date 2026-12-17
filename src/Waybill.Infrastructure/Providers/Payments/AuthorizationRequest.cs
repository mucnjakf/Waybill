namespace Waybill.Infrastructure.Providers.Payments;

internal sealed record AuthorizationRequest(Guid ShipmentId, decimal Amount, string Currency);
