using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Waybill.Harness;

/// <summary>
/// Exports the pools of a stage from its seed state, with only the database running. The data set is the same in every stage, so
/// the pools must be too: <see cref="Differences"/> compares their digests.
/// </summary>
public static class Pools
{
    private static readonly JsonSerializerOptions Indented = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
    };

    public static async Task ExportAsync(Stage stage, Budgets budgets)
    {
        var files = (await StageFiles.OfAsync(stage)).Built(stage);
        var compose = new Compose(stage, files);
        await compose.DownAsync();
        await DataVolume.RestoreAsync(stage);
        await Overlay.WriteAsync(stage, files, budgets, trackingReplicas: 1);
        await compose.UpAsync([], [Stage.Postgres]);

        Dictionary<string, int> rows = [];
        Dictionary<string, string> digests = [];
        IReadOnlyList<string> slots = [];
        try
        {
            Directory.CreateDirectory(files.Pools);
            foreach (var pool in Pool.Of(stage))
            {
                var lines = Lines(await compose.QueryAsync(pool.Database, pool.Sql));
                if (pool.Shuffled)
                {
                    new Random(Pool.Seed).Shuffle(lines);
                }

                var content = string.Join('\n', lines) + "\n";
                await File.WriteAllTextAsync(Path.Combine(files.Pools, pool.File), content);
                rows[pool.Name] = lines.Length;
                digests[pool.Name] = Convert.ToHexStringLower(
                    SHA256.HashData(Encoding.UTF8.GetBytes(content))
                );
                slots = pool.Name == Pool.Slots ? lines : slots;
            }
        }
        finally
        {
            await compose.DownAsync();
        }

        var bookable = slots.Select(line => line.Split(',')).ToList();
        var record = new PoolRecord
        {
            Stage = stage.Id,
            Rows = rows,
            Sha256 = digests,
            FewestSlotsInAnArea = bookable.GroupBy(slot => slot[1]).Min(area => area.Count()),
            FewestFreePlaces = bookable.Min(slot =>
                int.Parse(slot[2], CultureInfo.InvariantCulture)
            ),
            ExportedAt = DateTimeOffset.UtcNow,
        };
        await File.WriteAllTextAsync(files.PoolRecord, JsonSerializer.Serialize(record, Indented));
        Console.WriteLine(
            $"Pools of {stage.Id}: {string.Join(", ", rows.Select(pool => $"{pool.Key} {pool.Value}"))}."
        );
    }

    /// <summary>The exported pools of a stage, or nothing if they have not been exported.</summary>
    public static async Task<PoolRecord?> ReadAsync(Stage stage)
    {
        var files = await StageFiles.OfAsync(stage);
        return File.Exists(files.PoolRecord)
            ? JsonSerializer.Deserialize<PoolRecord>(
                await File.ReadAllTextAsync(files.PoolRecord),
                Indented
            )
            : null;
    }

    /// <summary>The pools whose content differs between the stages that have them.</summary>
    public static IReadOnlyList<string> Differences(IReadOnlyList<PoolRecord> records) =>
        [
            .. records
                .SelectMany(record => record.Sha256)
                .GroupBy(pool => pool.Key)
                .Where(pool => pool.Select(digest => digest.Value).Distinct().Count() > 1)
                .Select(pool => pool.Key),
        ];

    private static string[] Lines(string csv) =>
        csv.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
