using Waybill.Harness;

namespace Waybill.Analysis;

/// <summary>What it takes to run a stage (preregistration §4), counted as docs/deviations.md says (22 Dec 2026); lower is better.</summary>
/// <param name="Deployables">The application's services.</param>
/// <param name="Infrastructure">The gateway, the database server, the broker and every database.</param>
/// <param name="DescriptorLines">The lines of the tag's Compose file, without blank ones and comments.</param>
/// <param name="BuildSeconds">Building all images.</param>
/// <param name="StartSeconds">From starting the containers until all are healthy.</param>
public sealed record OperationalComplexity(
    int Deployables,
    int Infrastructure,
    int DescriptorLines,
    double BuildSeconds,
    double StartSeconds
)
{
    /// <summary>The geometric mean of the five ratios to S0, so that S0 has 1.</summary>
    public double CompositeAgainst(OperationalComplexity s0) =>
        Math.Pow(
            (double)Deployables
                / s0.Deployables
                * ((double)Infrastructure / s0.Infrastructure)
                * ((double)DescriptorLines / s0.DescriptorLines)
                * (BuildSeconds / s0.BuildSeconds)
                * (StartSeconds / s0.StartSeconds),
            1.0 / 5
        );

    public static async Task<OperationalComplexity> OfAsync(
        Stage stage,
        double buildSeconds,
        double startSeconds
    ) =>
        new(
            stage.Processes.Count,
            1 + stage.DataServices.Count + stage.SeedDatabases.Count,
            CountLines(
                await Tools.ReadAsync(
                    "git",
                    ["show", $"{stage.Tag}:deploy/compose/docker-compose.yaml"]
                )
            ),
            buildSeconds,
            startSeconds
        );

    public static int CountLines(string descriptor) =>
        descriptor
            .Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Count(line => !line.StartsWith('#'));
}
