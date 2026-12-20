using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using Waybill.Domain.Common;

namespace Waybill.Domain.Delivery;

/// <summary>The six digits with which a recipient collects parcels from a locker.</summary>
public sealed record PickupCode : ISingleValueObject<PickupCode, string>
{
    public const int Length = 6;

    private PickupCode(string value) => Value = value;

    public string Value { get; }

    public static PickupCode New() => new(RandomNumberGenerator.GetString("0123456789", Length));

    public static Result<PickupCode> Create(string? value) =>
        IsValid(value)
            ? new PickupCode(value)
            : new RuleViolation($"A pickup code has exactly {Length} digits.");

    public static PickupCode From(string value) =>
        Create(value) switch
        {
            PickupCode pickupCode => pickupCode,
            RuleViolation violation => throw new DomainException(violation.Reason),
        };

    public override string ToString() => Value;

    private static bool IsValid([NotNullWhen(true)] string? value) =>
        value is { Length: Length } && !value.AsSpan().ContainsAnyExceptInRange('0', '9');
}
