namespace Waybill.Harness;

/// <summary>One replay of a cut-over, kept as replay.json. It counts only if nothing excluded it.</summary>
public sealed record CutOverRecord
{
    public required PlannedReplay Replay { get; init; }

    public required int Attempt { get; init; }

    /// <summary>Why the attempt does not count; empty if it does.</summary>
    public required IReadOnlyList<string> Excluded { get; init; }

    public required Extraction Extraction { get; init; }

    public required DateTimeOffset ScriptStarted { get; init; }

    /// <summary>Nothing if the replay failed before it could be measured.</summary>
    public Downtime? Downtime { get; init; }

    public CutOverPhases? Phases { get; init; }

    /// <summary>The commits and images of both versions, and the data set of the first.</summary>
    public required BuildRecord FromBuild { get; init; }

    public required BuildRecord ToBuild { get; init; }

    public required SeedRecord SeedData { get; init; }

    public required TrialEnvironment Environment { get; init; }

    public required string Machine { get; init; }
}
