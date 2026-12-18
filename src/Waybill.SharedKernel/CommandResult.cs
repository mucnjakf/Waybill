namespace Waybill.SharedKernel;

/// <summary>
/// The outcome of a command that targets an existing resource: the success value, a
/// <see cref="NotFound"/> when the resource does not exist, or a <see cref="RuleViolation"/> when a
/// business rule refuses the change. Matching on it must cover all three cases.
/// </summary>
public union CommandResult<T>(T, NotFound, RuleViolation)
    where T : notnull;
