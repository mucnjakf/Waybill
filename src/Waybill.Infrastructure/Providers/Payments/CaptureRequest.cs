namespace Waybill.Infrastructure.Providers.Payments;

internal sealed record CaptureRequest(decimal Amount, string Currency);
