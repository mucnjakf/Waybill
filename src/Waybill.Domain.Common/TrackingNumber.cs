using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Cryptography;

namespace Waybill.Domain.Common;

/// <summary>The public reference of a shipment: <c>WB</c> followed by twelve digits.</summary>
public sealed record TrackingNumber : ISingleValueObject<TrackingNumber, string>
{
    public const string Prefix = "WB";

    public const int DigitCount = 12;

    private const int TotalLength = 14;

    private TrackingNumber(string value) => Value = value;

    public string Value { get; }

    public static TrackingNumber New() =>
        new(
            string.Create(
                CultureInfo.InvariantCulture,
                $"{Prefix}{RandomNumberGenerator.GetInt32(0, 1_000_000):D6}{RandomNumberGenerator.GetInt32(0, 1_000_000):D6}"
            )
        );

    public static Result<TrackingNumber> Create(string? value) =>
        IsValid(value)
            ? new TrackingNumber(value)
            : new RuleViolation(
                $"A tracking number is '{Prefix}' followed by {DigitCount} digits."
            );

    public static TrackingNumber From(string value) =>
        Create(value) switch
        {
            TrackingNumber trackingNumber => trackingNumber,
            RuleViolation violation => throw new DomainException(violation.Reason),
        };

    public override string ToString() => Value;

    private static bool IsValid([NotNullWhen(true)] string? value) =>
        value is { Length: TotalLength }
        && value.StartsWith(Prefix, StringComparison.Ordinal)
        && !value.AsSpan(Prefix.Length).ContainsAnyExceptInRange('0', '9');
}
