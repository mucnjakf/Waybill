namespace Waybill.Application.Delivery;

/// <summary>The parcels could not be handed over, for the given reason.</summary>
public sealed record FailedAttempt(string Reason);
