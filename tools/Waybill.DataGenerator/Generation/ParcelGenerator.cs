using Waybill.DataGenerator.Rows;
using Waybill.Domain.Common;

namespace Waybill.DataGenerator.Generation;

/// <summary>What is sent and how: the number of parcels, their sizes and the service level.</summary>
public static class ParcelGenerator
{
    public static IReadOnlyList<(int Value, int Weight)> ParcelCounts { get; } =
    [(1, 75), (2, 18), (3, 7)];

    /// <summary>Weight ranges in kilograms, following the tariff's weight bands.</summary>
    public static IReadOnlyList<(
        (decimal Min, decimal Max) Value,
        int Weight
    )> WeightRanges { get; } =
    [((0.1m, 1m), 25), ((1.1m, 3m), 35), ((3.1m, 5m), 20), ((5.1m, 10m), 13), ((10.1m, 30m), 7)];

    public static IReadOnlyList<(ServiceLevel Value, int Weight)> ServiceLevels { get; } =
    [(ServiceLevel.Economy, 25), (ServiceLevel.Standard, 55), (ServiceLevel.Express, 20)];

    public static IReadOnlyList<ParcelRow> Parcels(DataSetRandom random) =>
        [.. Enumerable.Range(0, random.Weighted(ParcelCounts)).Select(_ => Parcel(random))];

    public static ServiceLevel PickServiceLevel(DataSetRandom random) =>
        random.Weighted(ServiceLevels);

    private static ParcelRow Parcel(DataSetRandom random)
    {
        var (min, max) = random.Weighted(WeightRanges);
        var weightKg = random.Between((int)(min * 10), (int)(max * 10)) / 10m;
        var length = random.Between(15, 80);
        var width = random.Between(10, length);
        var height = random.Between(5, width);
        return new ParcelRow(weightKg, length, width, height);
    }
}
