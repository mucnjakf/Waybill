// Turns what the experiments recorded into the results of the preregistration, section 9. See README.md in this folder.
using Waybill.Analysis;
using Waybill.Harness;

const string Usage = """
    Usage, from the repository root:
      dotnet run --project experiments/analysis -- static
      dotnet run --project experiments/analysis -- quality
      dotnet run --project experiments/analysis -- campaign <name> --prices <file> [--build-times <name>]
    """;

var repository = (await Tools.ReadAsync("git", ["rev-parse", "--show-toplevel"])).Trim();
var results = Path.Combine(repository, "experiments", "analysis", "results");
switch (args)
{
    case ["static"]:
        await StaticMetrics.RunAsync(Path.Combine(results, "static"));
        return 0;
    case ["quality"]:
        await CodeQuality.RunAsync(
            Path.Combine(repository, "experiments", "analysis"),
            Path.Combine(results, "static")
        );
        return 0;
    case ["campaign", var name, "--prices", var prices, .. var rest]
        when rest is [] or ["--build-times", _]:
        await CampaignAnalysis.RunAsync(
            await Campaign.FolderOfAsync(name),
            PriceList.Read(prices),
            Path.Combine(results, name),
            Path.Combine(results, "static", "maintainability.csv"),
            rest is [_, var builds]
                ? Path.Combine(await Campaign.FolderOfAsync(builds), BuildTimes.File)
                : null
        );
        return 0;
    default:
        Console.Error.WriteLine(Usage);
        return 2;
}
