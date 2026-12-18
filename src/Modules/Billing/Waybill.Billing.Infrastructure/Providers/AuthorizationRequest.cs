namespace Waybill.Billing.Infrastructure.Providers;

internal sealed record AuthorizationRequest(Guid ShipmentId, decimal Amount, string Currency);
