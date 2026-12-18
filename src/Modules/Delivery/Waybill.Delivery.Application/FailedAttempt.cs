namespace Waybill.Delivery.Application;

/// <summary>The parcels could not be handed over, for the given reason.</summary>
public sealed record FailedAttempt(string Reason);
