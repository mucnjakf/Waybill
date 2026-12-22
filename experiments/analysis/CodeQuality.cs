using System.Globalization;
using Waybill.Harness;

namespace Waybill.Analysis;

/// <summary>Cognitive complexity and duplication of the final tags (preregistration §9.3: reported descriptively, deciding nothing).</summary>
public static class CodeQuality
{
    public static async Task RunAsync(string analysisFolder, string folder)
    {
        List<string> rows =
        [
            "stage,files,lines,complexity,complexity_per_1000_lines,methods_above_0,methods_above_15,highest,clones,duplicated_lines",
        ];
        foreach (var stage in Stage.All)
        {
            await using var built = await StageAssemblies.OfAsync(
                stage,
                CognitiveComplexity.BuildProperties(analysisFolder)
            );
            var methods = CognitiveComplexity.From(built.BuildOutput).ByMethod.Values.ToList();
            if (methods.Count == 0)
            {
                throw new InvalidDataException(
                    $"The build of {stage.Id} reported no complexity at all: the analyzer did not run."
                );
            }

            var duplication = await Duplication.InAsync(built.Folder);
            rows.Add(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{stage.Id.ToUpperInvariant()},{duplication.Files},{duplication.Lines},{methods.Sum()},{1000.0 * methods.Sum() / duplication.Lines:0.0},{methods.Count},{methods.Count(value => value > 15)},{methods.Max()},{duplication.Clones},{duplication.DuplicatedLines}"
                )
            );
        }

        Directory.CreateDirectory(folder);
        await File.WriteAllLinesAsync(Path.Combine(folder, "code-quality.csv"), rows);
        rows.ForEach(Console.WriteLine);
    }
}
