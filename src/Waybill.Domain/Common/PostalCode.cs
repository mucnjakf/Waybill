using System.Diagnostics.CodeAnalysis;

namespace Waybill.Domain.Common;

/// <summary>A five-digit postal code.</summary>
public sealed record PostalCode : ISingleValueObject<PostalCode, string>
{
    public const int Length = 5;

    private PostalCode(string value) => Value = value;

    public string Value { get; }

    /// <summary>The postal region: the first digit, 0 to 9.</summary>
    public int Region => Value[0] - '0';

    /// <summary>The postal district: the first two digits, 0 to 99.</summary>
    public int District => (Value[0] - '0') * 10 + (Value[1] - '0');

    public static Result<PostalCode> Create(string? value) =>
        IsValid(value)
            ? new PostalCode(value)
            : new RuleViolation($"A postal code has exactly {Length} digits.");

    public static PostalCode From(string value) =>
        Create(value) switch
        {
            PostalCode postalCode => postalCode,
            RuleViolation violation => throw new DomainException(violation.Reason),
        };

    public override string ToString() => Value;

    private static bool IsValid([NotNullWhen(true)] string? value) =>
        value is { Length: Length } && !value.AsSpan().ContainsAnyExceptInRange('0', '9');
}
