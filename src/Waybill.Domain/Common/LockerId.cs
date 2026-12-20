using System.Diagnostics.CodeAnalysis;

namespace Waybill.Domain.Common;

/// <summary>
/// Identifies a parcel locker: <c>L</c>, the two-digit area number, a dash, and the locker's number
/// within the area, for example <c>L02-1</c>.
/// </summary>
public sealed record LockerId : ISingleValueObject<LockerId, string>
{
    private LockerId(string value) => Value = value;

    public string Value { get; }

    public static Result<LockerId> Create(string? value) =>
        IsValid(value)
            ? new LockerId(value)
            : new RuleViolation(
                "A locker identifier looks like L02-1: the area in two digits and the number of the locker."
            );

    public static LockerId From(string value) =>
        Create(value) switch
        {
            LockerId lockerId => lockerId,
            RuleViolation violation => throw new DomainException(violation.Reason),
        };

    public override string ToString() => Value;

    private static bool IsValid([NotNullWhen(true)] string? value) =>
        value is ['L', var areaTens, var areaUnits, '-', var number]
        && char.IsAsciiDigit(areaTens)
        && char.IsAsciiDigit(areaUnits)
        && char.IsAsciiDigit(number);
}
