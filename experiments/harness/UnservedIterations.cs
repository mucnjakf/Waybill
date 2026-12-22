namespace Waybill.Harness;

/// <summary>Iterations k6 could not start at a moment because every virtual user was waiting for the system under test.</summary>
public sealed record UnservedIterations(long Milliseconds, string Phase, long Count);
