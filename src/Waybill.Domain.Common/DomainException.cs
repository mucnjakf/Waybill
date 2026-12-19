namespace Waybill.Domain.Common;

/// <summary>
/// Thrown when an invariant is broken, which indicates a programming error rather than an expected
/// situation. Expected refusals are returned as a <see cref="RuleViolation"/> instead.
/// </summary>
public sealed class DomainException : Exception
{
    public DomainException() { }

    public DomainException(string message)
        : base(message) { }

    public DomainException(string message, Exception innerException)
        : base(message, innerException) { }
}
