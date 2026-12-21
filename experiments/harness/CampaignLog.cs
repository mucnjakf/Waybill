using System.Text.Json;

namespace Waybill.Harness;

/// <summary>
/// What has happened in a campaign, one JSON line per event in log.jsonl, appended and never rewritten. A campaign continues after the
/// last trial kept; an attempt started but never ended was interrupted, and is logged as excluded when the campaign continues.
/// </summary>
public sealed class CampaignLog
{
    private readonly string file;
    private readonly List<CampaignEntry> entries;

    private CampaignLog(string file, List<CampaignEntry> entries)
    {
        this.file = file;
        this.entries = entries;
    }

    public IReadOnlyList<CampaignEntry> Entries => entries;

    public static CampaignLog Read(string file) =>
        new(
            file,
            File.Exists(file)
                ?
                [
                    .. File.ReadLines(file)
                        .Where(line => line.Length > 0)
                        .Select(line =>
                            JsonSerializer.Deserialize<CampaignEntry>(line, CampaignPlan.Json)!
                        ),
                ]
                : []
        );

    public bool IsKept(int number) =>
        entries.Any(entry => entry.Number == number && entry.Event == CampaignEvent.Kept);

    public int AttemptsAt(int number) =>
        entries
            .Where(entry => entry.Number == number)
            .Select(entry => entry.Attempt)
            .DefaultIfEmpty(0)
            .Max();

    /// <summary>The attempts started but never ended: the campaign was interrupted in them.</summary>
    public IReadOnlyList<CampaignEntry> Interrupted() =>
        [
            .. entries
                .GroupBy(entry => (entry.Number, entry.Attempt))
                .Where(attempt => attempt.All(entry => entry.Event == CampaignEvent.Started))
                .Select(attempt => attempt.First()),
        ];

    public void Append(
        int number,
        int attempt,
        CampaignEvent happened,
        IReadOnlyList<string> reasons
    )
    {
        var entry = new CampaignEntry
        {
            Number = number,
            Attempt = attempt,
            Event = happened,
            At = DateTimeOffset.UtcNow,
            Reasons = reasons,
        };
        entries.Add(entry);
        File.AppendAllText(file, JsonSerializer.Serialize(entry, CampaignPlan.Line) + "\n");
    }
}
