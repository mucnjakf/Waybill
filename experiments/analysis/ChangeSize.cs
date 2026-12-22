using System.Globalization;
using Waybill.Harness;

namespace Waybill.Analysis;

/// <summary>The size of a change between two versions (preregistration §7.2), read from git.</summary>
/// <remarks>
/// Churn is lines added plus lines deleted in src, tests and deploy, without generated files: lock files, the designer and snapshot
/// files of EF Core, Wolverine's handler code and the generated Compose file.
/// </remarks>
public sealed record ChangeSize
{
    private static readonly string[] Counted =
    [
        "src",
        "tests",
        "deploy",
        ":!*packages.lock.json",
        ":!*.Designer.cs",
        ":!*ModelSnapshot.cs",
        ":!*/Internal/Generated/*",
        ":!*docker-compose.yaml",
    ];

    public required int Churn { get; init; }

    /// <summary>The churn in the acceptance tests, which are the same in every stage for a feature.</summary>
    public required int AcceptanceTestChurn { get; init; }

    public required int Files { get; init; }

    /// <summary>The bounded contexts with a change in src, by the folder or project of the file.</summary>
    public required IReadOnlyList<string> Modules { get; init; }

    public static async Task<ChangeSize> BetweenAsync(string from, string to)
    {
        var rows = (
            await Tools.ReadAsync(
                "git",
                ["diff", "--numstat", "-M", "-z", from, to, "--", .. Counted]
            )
        ).Split('\0', StringSplitOptions.None);
        var churn = 0;
        var acceptance = 0;
        List<string> files = [];
        for (var i = 0; i < rows.Length && rows[i].Length > 0; i++)
        {
            var columns = rows[i].Split('\t');
            var lines = Lines(columns[0]) + Lines(columns[1]);
            // A renamed file has an empty name here, and its old and new names in the next two fields.
            var name = columns[2];
            if (name.Length == 0)
            {
                name = rows[i + 2];
                i += 2;
            }

            churn += lines;
            files.Add(name);
            if (name.StartsWith("tests/Waybill.AcceptanceTests/", StringComparison.Ordinal))
            {
                acceptance += lines;
            }
        }

        return new ChangeSize
        {
            Churn = churn,
            AcceptanceTestChurn = acceptance,
            Files = files.Count,
            Modules =
            [
                .. ModuleMap.Contexts.Where(context =>
                    files.Any(file =>
                        file.StartsWith("src/", StringComparison.Ordinal)
                        && file.Split('/', '.').Contains(context)
                    )
                ),
            ],
        };
    }

    /// <summary>A binary file has no lines.</summary>
    private static int Lines(string count) =>
        count == "-" ? 0 : int.Parse(count, CultureInfo.InvariantCulture);
}
