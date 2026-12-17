namespace Waybill.Application.Delivery;

/// <summary>The parcels were handed over to the named person.</summary>
public sealed record SuccessfulAttempt(string ReceivedBy);
