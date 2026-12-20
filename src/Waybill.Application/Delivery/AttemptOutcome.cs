namespace Waybill.Application.Delivery;

/// <summary>What happened at a delivery attempt.</summary>
public union AttemptOutcome(SuccessfulAttempt, LockerPlacement, FailedAttempt);
