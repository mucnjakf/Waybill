namespace Waybill.AcceptanceTests.Contract;

public sealed record RecordAttemptRequest(
    AttemptResult Outcome,
    string? ReceivedBy,
    string? Reason
);
