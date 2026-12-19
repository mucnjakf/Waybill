using System.Diagnostics.CodeAnalysis;

namespace Waybill.Domain.Common;

/// <summary>A two-letter ISO 3166-1 alpha-2 country code, stored in upper case.</summary>
public sealed record CountryCode : ISingleValueObject<CountryCode, string>
{
    private CountryCode(string value) => Value = value;

    public string Value { get; }

    public static Result<CountryCode> Create(string? value) =>
        IsValid(value)
            ? new CountryCode(value.ToUpperInvariant())
            : new RuleViolation("A country code is a two-letter ISO 3166-1 code.");

    public static CountryCode From(string value) =>
        Create(value) switch
        {
            CountryCode countryCode => countryCode,
            RuleViolation violation => throw new DomainException(violation.Reason),
        };

    public override string ToString() => Value;

    private static bool IsValid([NotNullWhen(true)] string? value) =>
        value is { Length: 2 } && char.IsAsciiLetter(value[0]) && char.IsAsciiLetter(value[1]);
}
