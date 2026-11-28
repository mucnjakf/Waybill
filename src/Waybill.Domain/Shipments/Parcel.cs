using System.Globalization;
using Waybill.Domain.Common;

namespace Waybill.Domain.Shipments;

/// <summary>A single physical package within a shipment. Created only through <see cref="Create"/>.</summary>
public sealed record Parcel
{
    public const decimal MaxWeightKg = 30m;

    public const int MaxSideCm = 200;

    private Parcel() { }

    private Parcel(decimal weightKg, int lengthCm, int widthCm, int heightCm)
    {
        WeightKg = weightKg;
        LengthCm = lengthCm;
        WidthCm = widthCm;
        HeightCm = heightCm;
    }

    public decimal WeightKg { get; private init; }

    public int LengthCm { get; private init; }

    public int WidthCm { get; private init; }

    public int HeightCm { get; private init; }

    public static Result<Parcel> Create(decimal weightKg, int lengthCm, int widthCm, int heightCm)
    {
        if (weightKg is <= 0m or > MaxWeightKg)
        {
            return new RuleViolation(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"A parcel must weigh more than 0 kg and at most {MaxWeightKg} kg."
                )
            );
        }

        if (!IsValidSide(lengthCm) || !IsValidSide(widthCm) || !IsValidSide(heightCm))
        {
            return new RuleViolation(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Each side of a parcel must be between 1 cm and {MaxSideCm} cm."
                )
            );
        }

        return new Parcel(weightKg, lengthCm, widthCm, heightCm);
    }

    private static bool IsValidSide(int centimetres) => centimetres is >= 1 and <= MaxSideCm;
}
