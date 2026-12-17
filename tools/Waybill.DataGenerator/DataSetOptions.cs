using System.ComponentModel.DataAnnotations;

namespace Waybill.DataGenerator;

/// <summary>The size and seed of the data set (preregistration §5.1).</summary>
public sealed class DataSetOptions
{
    public const string Section = "DataSet";

    /// <summary>The preregistered seed. The same seed and generator version give the same data set.</summary>
    public int Seed { get; init; } = 20261128;

    [Range(1, 1_000_000)]
    public int Shipments { get; init; } = 100_000;

    /// <summary>How many days of pickups lie before the first bookable date.</summary>
    [Range(MinHistoryDays, 365)]
    public int HistoryDays { get; init; } = 56;

    /// <summary>Delivered shipments were picked up at least a week before the first bookable date.</summary>
    public const int MinHistoryDays = 7;
}
