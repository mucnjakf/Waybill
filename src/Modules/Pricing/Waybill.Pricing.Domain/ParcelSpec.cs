using System.Globalization;
using Waybill.SharedKernel;

namespace Waybill.Pricing.Domain;

/// <summary>
/// The physical properties of a parcel that matter for its price. Created only through
/// <see cref="Create"/>, with the same limits as a parcel that can be booked.
/// </summary>
public sealed record ParcelSpec
{
    public const int MaxSideCm = 200;

    public const int MaxRegularSideCm = 100;

    private ParcelSpec(decimal weightKg, int lengthCm, int widthCm, int heightCm)
    {
        WeightKg = weightKg;
        LengthCm = lengthCm;
        WidthCm = widthCm;
        HeightCm = heightCm;
    }

    public decimal WeightKg { get; }

    public int LengthCm { get; }

    public int WidthCm { get; }

    public int HeightCm { get; }

    public bool IsOversized =>
        LengthCm > MaxRegularSideCm || WidthCm > MaxRegularSideCm || HeightCm > MaxRegularSideCm;

    public static Result<ParcelSpec> Create(
        decimal weightKg,
        int lengthCm,
        int widthCm,
        int heightCm
    )
    {
        if (weightKg is <= 0m or > TariffCatalog.MaxParcelWeightKg)
        {
            return new RuleViolation(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"A parcel must weigh more than 0 kg and at most {TariffCatalog.MaxParcelWeightKg} kg."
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

        return new ParcelSpec(weightKg, lengthCm, widthCm, heightCm);
    }

    private static bool IsValidSide(int centimetres) => centimetres is >= 1 and <= MaxSideCm;
}
