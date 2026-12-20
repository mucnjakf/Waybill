namespace Waybill.Domain.Pricing;

/// <summary>The physical properties of a parcel that matter for its price.</summary>
public sealed record ParcelSpec(decimal WeightKg, int LengthCm, int WidthCm, int HeightCm)
{
    public const int MaxRegularSideCm = 100;

    public bool IsOversized =>
        LengthCm > MaxRegularSideCm || WidthCm > MaxRegularSideCm || HeightCm > MaxRegularSideCm;
}
