using Microsoft.Extensions.Logging;
using Waybill.DataGenerator.Rows;

namespace Waybill.DataGenerator;

internal static partial class GeneratorLog
{
    public static void Generated(ILogger logger, DataSet dataSet, int seed, TimeSpan elapsed) =>
        Generated(
            logger,
            dataSet.Shipments.Count,
            dataSet.TrackingEvents.Count,
            dataSet.Notifications.Count,
            dataSet.PickupSlots.Count,
            seed,
            elapsed
        );

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Generated {Shipments} shipments, {Events} tracking events, {Notifications} notifications and {Slots} pickup slots from seed {Seed} in {Elapsed}."
    )]
    private static partial void Generated(
        ILogger logger,
        int shipments,
        int events,
        int notifications,
        int slots,
        int seed,
        TimeSpan elapsed
    );

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded the databases in {Elapsed}.")]
    public static partial void Seeded(ILogger logger, TimeSpan elapsed);
}
