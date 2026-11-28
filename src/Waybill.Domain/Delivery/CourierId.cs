using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Waybill.Domain.Common;

namespace Waybill.Domain.Delivery;

/// <summary>
/// Identifies a courier: <c>C</c>, the two-digit area number, a dash, and the courier's number within
/// the area, for example <c>C07-2</c>.
/// </summary>
public sealed record CourierId : ISingleValueObject<CourierId, string>
{
    public const int CouriersPerArea = 2;

    private CourierId(string value) => Value = value;

    public string Value { get; }

    /// <summary>The courier who serves a pickup in an area; consecutive pickups alternate between couriers.</summary>
    public static CourierId For(DeliveryArea area, int pickupSequence) =>
        new(
            string.Create(
                CultureInfo.InvariantCulture,
                $"C{area.Value:D2}-{pickupSequence % CouriersPerArea + 1}"
            )
        );

    public static Result<CourierId> Create(string? value) =>
        IsValid(value)
            ? new CourierId(value)
            : new RuleViolation(
                "A courier identifier looks like C07-2: area 01 to 20, courier 1 or 2."
            );

    public static CourierId From(string value) =>
        Create(value) switch
        {
            CourierId courierId => courierId,
            RuleViolation violation => throw new DomainException(violation.Reason),
        };

    public override string ToString() => Value;

    private static bool IsValid([NotNullWhen(true)] string? value)
    {
        if (
            value is not { Length: 5 }
            || value[0] != 'C'
            || !char.IsAsciiDigit(value[1])
            || !char.IsAsciiDigit(value[2])
            || value[3] != '-'
            || !char.IsAsciiDigit(value[4])
        )
        {
            return false;
        }

        var area = (value[1] - '0') * 10 + (value[2] - '0');
        var courier = value[4] - '0';
        return area is >= 1 and <= DeliveryArea.Count && courier is >= 1 and <= CouriersPerArea;
    }
}
