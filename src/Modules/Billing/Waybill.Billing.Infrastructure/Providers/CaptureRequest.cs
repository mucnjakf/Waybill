namespace Waybill.Billing.Infrastructure.Providers;

internal sealed record CaptureRequest(decimal Amount, string Currency);
