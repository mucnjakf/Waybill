namespace Waybill.DataGenerator.Rows;

/// <summary>One delivery attempt, serialised into the job's <c>attempts</c> column as EF Core stores it.</summary>
public sealed record AttemptRow(
    DateTimeOffset AttemptedAt,
    bool Successful,
    string? ReceivedBy,
    string? FailureReason
);
