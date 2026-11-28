namespace Waybill.Domain.Common;

/// <summary>
/// A value object that wraps a single primitive value, such as an identifier or a validated code.
/// </summary>
/// <remarks>
/// <see cref="From"/> recreates an instance from a value that has already been validated, for example
/// one read from the database, and throws if the value is invalid. Untrusted input goes through the
/// type's own <c>Create</c> method, which returns a <see cref="Result{T}"/> instead.
/// </remarks>
public interface ISingleValueObject<TSelf, TValue>
    where TSelf : ISingleValueObject<TSelf, TValue>
    where TValue : notnull
{
    TValue Value { get; }

    static abstract TSelf From(TValue value);
}
