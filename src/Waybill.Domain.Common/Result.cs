namespace Waybill.Domain.Common;

/// <summary>
/// The outcome of a domain operation that a business rule may refuse: either the success value or a
/// <see cref="RuleViolation"/>. Matching on it must cover both cases, which the compiler enforces.
/// </summary>
public union Result<T>(T, RuleViolation)
    where T : notnull;
