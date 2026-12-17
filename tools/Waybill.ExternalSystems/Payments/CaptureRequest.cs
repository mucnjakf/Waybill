namespace Waybill.ExternalSystems.Payments;

public sealed record CaptureRequest(decimal Amount, string Currency);
