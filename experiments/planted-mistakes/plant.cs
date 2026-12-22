// Plants the mistakes of mistakes.json one at a time in the final version of every stage and runs the
// acceptance suite on each, to see how many the suite finds. See README.md in this folder.

#:property PublishAot=false
#:property RestorePackagesWithLockFile=false

using System.Diagnostics;
using System.Text.Json;
using System.Xml.Linq;

const string Suite = "tests/Waybill.AcceptanceTests";
const string Unchanged = "none";
string[] stages = ["s0-final", "s1-final", "s2-final"];

if (args is not ["check"] and not ["run", _, ..])
{
    Console.Error.WriteLine(
        "Usage: dotnet run plant.cs -- check | run <result.csv> [<mistake>...]"
    );
    return 2;
}

var repository = (
    await RequireAsync(Environment.CurrentDirectory, "git", "rev-parse", "--show-toplevel")
).Trim();
using var list = JsonDocument.Parse(
    await File.ReadAllTextAsync(
        Path.Combine(repository, "experiments/planted-mistakes/mistakes.json")
    )
);
var mistakes = list.RootElement.EnumerateArray().Select(Mistake.Read).ToList();
var workspace = Directory.CreateTempSubdirectory("waybill-plant-").FullName;

try
{
    foreach (var stage in stages)
    {
        await RequireAsync(
            repository,
            "git",
            "worktree",
            "add",
            "--detach",
            FolderOf(stage),
            stage
        );
    }

    if (args is ["run", var resultFile, .. var only])
    {
        await RunAllAsync(Path.GetFullPath(resultFile), only);
    }
    else
    {
        await Task.WhenAll(stages.Select(CheckAsync));
    }

    return 0;
}
finally
{
    foreach (var stage in stages)
    {
        await RunAsync(repository, "git", "worktree", "remove", "--force", FolderOf(stage));
    }

    Directory.Delete(workspace, recursive: true);
}

string FolderOf(string stage) => Path.Combine(workspace, stage);

// Every mistake must apply to every stage, and the code must still compile with all of them.
async Task CheckAsync(string stage)
{
    var sources = new Dictionary<string, string>();
    foreach (var mistake in mistakes)
    {
        var path = FileOf(stage, mistake);
        var original = await File.ReadAllTextAsync(path);
        var planted = mistake.PlantIn(sources.GetValueOrDefault(path, original));
        if (planted is null && mistake.PlantIn(original) is null)
        {
            throw new InvalidOperationException($"{mistake.Id} does not apply to {stage}.");
        }

        // Two mistakes may change the same place; the second is then only checked to apply.
        sources[path] = planted ?? sources[path];
    }

    foreach (var (path, text) in sources)
    {
        await File.WriteAllTextAsync(path, text);
    }

    await BuildAsync(stage);
    Console.WriteLine($"{stage}: {mistakes.Count} mistakes apply and compile.");
}

// One system at a time, with nothing else running. Results are written as they come: a second start with the
// same file goes on where the first one stopped.
async Task RunAllAsync(string resultFile, string[] only)
{
    Directory.CreateDirectory(Path.GetDirectoryName(resultFile)!);
    if (!File.Exists(resultFile))
    {
        await File.WriteAllTextAsync(
            resultFile,
            "stage,mistake,module,passed,failed,failed_tests\n"
        );
    }

    var done = (await File.ReadAllLinesAsync(resultFile))
        .Select(line =>
            line.Split(',') is [var stage, var mistake, ..] ? (stage, mistake) : default
        )
        .ToHashSet();
    foreach (var stage in stages)
    {
        if (!done.Contains((stage, Unchanged)))
        {
            await BuildAsync(stage);
            var failed = await RecordAsync(resultFile, stage, Unchanged, "");
            if (failed > 0)
            {
                throw new InvalidOperationException(
                    $"The suite fails on {stage} without a mistake."
                );
            }
        }

        foreach (
            var mistake in mistakes.Where(mistake =>
                !done.Contains((stage, mistake.Id)) && (only is [] || only.Contains(mistake.Id))
            )
        )
        {
            var path = FileOf(stage, mistake);
            var original = await File.ReadAllBytesAsync(path);
            await File.WriteAllTextAsync(
                path,
                mistake.PlantIn(await File.ReadAllTextAsync(path))
                    ?? throw new InvalidOperationException(
                        $"{mistake.Id} does not apply to {stage}."
                    )
            );
            await BuildAsync(stage);
            await RecordAsync(resultFile, stage, mistake.Id, mistake.Module);
            await File.WriteAllBytesAsync(path, original);
        }
    }
}

string FileOf(string stage, Mistake mistake) =>
    Directory.GetFiles(
        Path.Combine(FolderOf(stage), "src"),
        mistake.File,
        SearchOption.AllDirectories
    )
        is [var only]
        ? only
        : throw new InvalidOperationException($"{stage} does not have exactly one {mistake.File}.");

// A planted mistake may leave something unused, which is a warning, not what is tested here.
async Task BuildAsync(string stage) =>
    await RequireAsync(FolderOf(stage), "dotnet", "build", Suite, "-p:TreatWarningsAsErrors=false");

async Task<int> RecordAsync(string resultFile, string stage, string mistake, string module)
{
    var report = $"{stage}-{mistake}.xml";
    var (_, output) = await RunAsync(
        FolderOf(stage),
        "dotnet",
        "test",
        "--project",
        Suite,
        "--no-build",
        "--results-directory",
        workspace,
        "--report-xunit-xml",
        "--report-xunit-xml-filename",
        report
    );
    var path = Path.Combine(workspace, report);
    if (!File.Exists(path))
    {
        throw new InvalidOperationException(
            $"{stage} with {mistake} wrote no test report:\n{output}"
        );
    }

    var tests = XDocument.Load(path).Descendants("test").ToList();
    var failed = tests
        .Where(test => test.Attribute("result")!.Value != "Pass")
        .Select(test => test.Attribute("name")!.Value.Split('.')[^1])
        .Order(StringComparer.Ordinal)
        .ToList();
    await File.AppendAllTextAsync(
        resultFile,
        $"{stage},{mistake},{module},{tests.Count - failed.Count},{failed.Count},{string.Join(';', failed)}\n"
    );
    Console.WriteLine(
        $"{DateTime.Now:HH:mm:ss} {stage} {mistake}: {failed.Count} of {tests.Count} tests failed"
    );
    return failed.Count;
}

static async Task<string> RequireAsync(string folder, string program, params string[] arguments)
{
    var (exitCode, output) = await RunAsync(folder, program, arguments);
    return exitCode == 0
        ? output
        : throw new InvalidOperationException(
            $"{program} {string.Join(' ', arguments)}:\n{output}"
        );
}

static async Task<(int ExitCode, string Output)> RunAsync(
    string folder,
    string program,
    params string[] arguments
)
{
    var start = new ProcessStartInfo(program, arguments)
    {
        WorkingDirectory = folder,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
    };
    // Every stage is built with the package versions it was committed with.
    start.Environment["CI"] = "true";
    using var process = Process.Start(start)!;
    var output = process.StandardOutput.ReadToEndAsync();
    var errors = process.StandardError.ReadToEndAsync();
    await process.WaitForExitAsync();
    return (process.ExitCode, await output + await errors);
}

/// <summary>One place in the code and what a mistake makes of it. A stage that words the place differently has an alternative.</summary>
internal sealed record Mistake(
    string Id,
    string Module,
    string File,
    int? Occurrence,
    IReadOnlyList<(string Find, string Replace)> Edits
)
{
    public static Mistake Read(JsonElement json) =>
        new(
            Text(json, "id"),
            Text(json, "module"),
            Text(json, "file"),
            json.TryGetProperty("occurrence", out var occurrence) ? occurrence.GetInt32() : null,
            json.TryGetProperty("alternative", out var alternative)
                ? [Edit(json), Edit(alternative)]
                : [Edit(json)]
        );

    /// <summary>The source with the mistake, or null if its place is missing or not unique.</summary>
    public string? PlantIn(string source)
    {
        foreach (var (find, replace) in Edits)
        {
            var parts = source.Split(find);
            if (parts.Length > 1 && (Occurrence is not null || parts.Length == 2))
            {
                var at = Occurrence ?? 1;
                return string.Join(find, parts[..at]) + replace + string.Join(find, parts[at..]);
            }
        }

        return null;
    }

    private static (string, string) Edit(JsonElement json) =>
        (Text(json, "find"), Text(json, "replace"));

    private static string Text(JsonElement json, string name) =>
        json.GetProperty(name).GetString()!;
}
