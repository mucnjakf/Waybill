using Waybill.DataGenerator.Generation;
using Waybill.DataGenerator.Rows;
using Waybill.Delivery.Infrastructure.Persistence.Seeding;

namespace Waybill.DataGenerator.Tests.Support;

/// <summary>Small data sets with the preregistered seed and calendar.</summary>
internal static class TestDataSets
{
    public static readonly PickupSlotOptions PickupSlots = new()
    {
        FirstDate = new DateOnly(2027, 1, 4),
        Days = 14,
        Capacity = 5000,
    };

    public static readonly DateTimeOffset HistoryEnd = new(2027, 1, 4, 0, 0, 0, TimeSpan.Zero);

    private static readonly Lazy<DataSet> Shared = new(() => Generate(shipments: 2000));

    /// <summary>2,000 shipments, generated once for the tests that only read them.</summary>
    public static DataSet Small => Shared.Value;

    public static DataSet Generate(int shipments, int seed = 20261128) =>
        DataSetGenerator.Generate(
            new DataSetOptions
            {
                Seed = seed,
                Shipments = shipments,
                HistoryDays = 56,
            },
            PickupSlots
        );
}
