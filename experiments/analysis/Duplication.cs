using System.Text.Json;
using Waybill.Harness;

namespace Waybill.Analysis;

/// <summary>Repeated code in a stage's src folder, found by jscpd with its default limits of 5 lines and 50 tokens.</summary>
/// <remarks>Generated code is left out: EF Core's migrations and Wolverine's handlers.</remarks>
public sealed record Duplication(int Files, int Lines, int Clones, int DuplicatedLines)
{
    private const string Tool = "jscpd@4.3.0";

    public static async Task<Duplication> InAsync(string checkout)
    {
        var report = Directory.CreateTempSubdirectory("waybill-duplication-");
        try
        {
            await Tools.ReadAsync(
                // On Windows npx is a script, which only works when the command processor starts it.
                OperatingSystem.IsWindows()
                    ? "cmd"
                    : "npx",
                [
                    .. OperatingSystem.IsWindows() ? (string[])["/c", "npx"] : [],
                    "--yes",
                    Tool,
                    "src",
                    "--format",
                    "csharp",
                    "--ignore",
                    "**/bin/**,**/obj/**,**/Migrations/**,**/Internal/Generated/**",
                    "--reporters",
                    "json",
                    "--output",
                    report.FullName,
                ],
                checkout
            );
            using var json = JsonDocument.Parse(
                await File.ReadAllTextAsync(Path.Combine(report.FullName, "jscpd-report.json"))
            );
            var total = json.RootElement.GetProperty("statistics").GetProperty("total");
            return new Duplication(
                total.GetProperty("sources").GetInt32(),
                total.GetProperty("lines").GetInt32(),
                total.GetProperty("clones").GetInt32(),
                total.GetProperty("duplicatedLines").GetInt32()
            );
        }
        finally
        {
            report.Delete(recursive: true);
        }
    }
}
