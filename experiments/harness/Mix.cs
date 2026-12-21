namespace Waybill.Harness;

/// <summary>
/// An operation mix in thousandths. Requests are assigned in blocks of 1,000: every block holds each operation exactly as often as
/// its share says, in an order shuffled once with a fixed seed, so every stage and every trial gets the same sequence.
/// </summary>
public sealed record Mix
{
    public const int BlockSize = 1000;

    private Mix(string name, IReadOnlyDictionary<Operation, int> perMille)
    {
        if (perMille.Values.Sum() != BlockSize)
        {
            throw new ArgumentException($"The shares of {name} must add up to {BlockSize}.");
        }

        Name = name;
        PerMille = perMille;
    }

    public string Name { get; }

    public IReadOnlyDictionary<Operation, int> PerMille { get; }

    /// <summary>The steady-state mix (preregistration §5.2).</summary>
    public static Mix Steady { get; } =
        new(
            "steady",
            new Dictionary<Operation, int>
            {
                [Operation.O1] = 650,
                [Operation.O2] = 50,
                [Operation.O3] = 100,
                [Operation.O5] = 80,
                [Operation.O9] = 60,
                [Operation.O10] = 50,
                [Operation.O4] = 10,
            }
        );

    /// <summary>
    /// The scalability mix (preregistration §5.3): O1 at 90 %, the other operations keeping their shares relative to each other in
    /// the remaining 10 %, rounded to thousandths.
    /// </summary>
    public static Mix TrackingHeavy { get; } =
        new(
            "tracking-heavy",
            new Dictionary<Operation, int>
            {
                [Operation.O1] = 900,
                [Operation.O2] = 14,
                [Operation.O3] = 29,
                [Operation.O5] = 23,
                [Operation.O9] = 17,
                [Operation.O10] = 14,
                [Operation.O4] = 3,
            }
        );

    /// <summary>The operation of every place in a block.</summary>
    public IReadOnlyList<Operation> Block()
    {
        var block = PerMille
            .OrderBy(share => share.Key)
            .SelectMany(share => Enumerable.Repeat(share.Key, share.Value))
            .ToArray();
        new Random(Pool.Seed).Shuffle(block);
        return block;
    }

    /// <summary>The most requests of an operation among the first <paramref name="requests"/> of the sequence.</summary>
    public long MostOf(Operation operation, long requests) =>
        (requests + BlockSize - 1) / BlockSize * PerMille.GetValueOrDefault(operation);
}
