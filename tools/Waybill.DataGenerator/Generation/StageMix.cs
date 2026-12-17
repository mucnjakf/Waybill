namespace Waybill.DataGenerator.Generation;

/// <summary>
/// The preregistered mix (§5.1): 10 % awaiting pickup, 30 % in transit, 55 % delivered and 5 %
/// cancelled. The counts are exact, and their order is shuffled.
/// </summary>
public static class StageMix
{
    public static IReadOnlyList<(Stage Stage, int Percent)> Shares { get; } =
    [
        (Stage.AwaitingPickup, 10),
        (Stage.InTransit, 30),
        (Stage.Delivered, 55),
        (Stage.Cancelled, 5),
    ];

    public static Stage[] Plan(int shipments, DataSetRandom random)
    {
        var stages = new Stage[shipments];
        var next = 0;
        foreach (var (stage, percent) in Shares)
        {
            var count = stage == Shares[^1].Stage ? shipments - next : shipments * percent / 100;
            Array.Fill(stages, stage, next, count);
            next += count;
        }

        random.Shuffle(stages);
        return stages;
    }
}
