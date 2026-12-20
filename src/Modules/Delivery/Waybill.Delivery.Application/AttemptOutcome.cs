namespace Waybill.Delivery.Application;

/// <summary>What happened at a delivery attempt.</summary>
public union AttemptOutcome(SuccessfulAttempt, LockerPlacement, FailedAttempt);
