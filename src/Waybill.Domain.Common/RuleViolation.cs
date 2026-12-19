namespace Waybill.Domain.Common;

/// <summary>
/// An expected refusal: a business rule does not allow the requested change in the current state.
/// It is returned as a value inside a <see cref="Result{T}"/>, never thrown.
/// </summary>
public sealed record RuleViolation(string Reason);
