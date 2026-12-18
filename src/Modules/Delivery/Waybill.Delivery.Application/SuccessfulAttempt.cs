namespace Waybill.Delivery.Application;

/// <summary>The parcels were handed over to the named person.</summary>
public sealed record SuccessfulAttempt(string ReceivedBy);
