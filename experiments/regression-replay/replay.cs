// Replays the acceptance suite on every commit of a migration step and counts the regressions
// (preregistration, section 7.3). See README.md in this folder.

#:property PublishAot=false
#:property RestorePackagesWithLockFile=false

using System.Diagnostics;
using System.Globalization;
using System.Xml.Linq;

const string Suite = "tests/Waybill.AcceptanceTests";
const int RunsAfterFailure = 4;
const int ParallelBuilds = 2;

if (args is not [var from, var to, var resultFile])
{
    Console.Error.WriteLine("Usage: dotnet run replay.cs -- <start tag> <end tag> <result.csv>");
    return 2;
}

var repository = (await GitAsync("rev-parse", "--show-toplevel")).Trim();
var workspace = Directory.CreateTempSubdirectory("waybill-replay-").FullName;
string[] commits =
[
    (await GitAsync("rev-parse", $"{from}^{{commit}}")).Trim(),
    .. (await GitAsync("rev-list", "--reverse", $"{from}..{to}")).Split(
        '\n',
        StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
    ),
];

try
{
    foreach (var commit in commits)
    {
        await GitAsync("worktree", "add", "--detach", FolderOf(commit), commit);
    }

    Console.WriteLine($"Building {commits.Length} commits.");
    await Parallel.ForEachAsync(
        commits,
        new ParallelOptions { MaxDegreeOfParallelism = ParallelBuilds },
        async (commit, _) => await BuildAsync(commit)
    );

    // One system at a time, with nothing else running, so that no run disturbs another one.
    var results = new List<TestResult>();
    foreach (var commit in commits)
    {
        results.AddRange(await ReplayAsync(commit));
    }

    await WriteAsync(results);
    Report(results);
    return 0;
}
finally
{
    foreach (var commit in commits)
    {
        await RunAsync("git", repository, "worktree", "remove", "--force", FolderOf(commit));
    }
    Directory.Delete(workspace, recursive: true);
}

string FolderOf(string commit) => Path.Combine(workspace, Short(commit));

async Task BuildAsync(string commit)
{
    var (exitCode, output) = await RunAsync("dotnet", FolderOf(commit), "build", Suite);
    if (exitCode != 0)
    {
        throw new InvalidOperationException($"{Short(commit)} does not build:\n{output}");
    }
}

// Once, and again several times if a test fails, to tell a regression from an unstable test.
async Task<List<TestResult>> ReplayAsync(string commit)
{
    var results = await RunSuiteAsync(commit, run: 1);
    if (results.Exists(result => !result.Passed))
    {
        for (var run = 2; run <= 1 + RunsAfterFailure; run++)
        {
            results.AddRange(await RunSuiteAsync(commit, run));
        }
    }
    return results;
}

async Task<List<TestResult>> RunSuiteAsync(string commit, int run)
{
    var report = $"{Short(commit)}-{run}.xml";
    var (_, output) = await RunAsync(
        "dotnet",
        FolderOf(commit),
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
        throw new InvalidOperationException($"{Short(commit)} wrote no test report:\n{output}");
    }

    var results = XDocument
        .Load(path)
        .Descendants("test")
        .Select(test => new TestResult(
            commit,
            run,
            test.Attribute("name")!.Value,
            test.Attribute("result")!.Value == "Pass"
        ))
        .OrderBy(result => result.Test, StringComparer.Ordinal)
        .ToList();
    Console.WriteLine(
        $"{Short(commit)} run {run}: {results.Count(r => r.Passed)} of {results.Count} passed"
    );
    return results;
}

async Task WriteAsync(List<TestResult> results)
{
    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(resultFile))!);
    await File.WriteAllLinesAsync(
        resultFile,
        [
            "commit,run,test,result",
            .. results.Select(result =>
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{Short(result.Commit)},{result.Run},\"{result.Test.Replace("\"", "\"\"")}\",{(result.Passed ? "pass" : "fail")}"
                )
            ),
        ]
    );
}

// A test regresses at a commit if it fails there in every run. A regression event is a test that
// starts to fail; as long as it keeps failing, it is the same event.
void Report(List<TestResult> results)
{
    var failed = results
        .GroupBy(result => (result.Commit, result.Test))
        .ToDictionary(runs => runs.Key, runs => runs.All(result => !result.Passed));
    var baseline = results
        .Where(result => result.Commit == commits[0])
        .GroupBy(result => result.Test)
        .Where(runs => runs.All(result => result.Passed))
        .Select(runs => runs.Key)
        .ToList();
    var events = (
        from test in baseline
        from step in commits.Zip(commits.Skip(1))
        where FailsAt(step.Second, test) && !FailsAt(step.First, test)
        select (Commit: step.Second, Test: test)
    ).ToList();
    var unstable = results
        .GroupBy(result => (result.Commit, result.Test))
        .Where(runs => runs.Select(result => result.Passed).Distinct().Count() > 1)
        .Select(runs => runs.Key)
        .ToList();

    Console.WriteLine($"Tests passing at {from}: {baseline.Count}");
    Console.WriteLine($"Commits replayed after it: {commits.Length - 1}");
    Console.WriteLine($"Distinct regressed tests: {events.DistinctBy(e => e.Test).Count()}");
    Console.WriteLine($"Regression events: {events.Count}");
    events.ForEach(e => Console.WriteLine($"  {Short(e.Commit)} {e.Test}"));
    Console.WriteLine($"Unstable results: {unstable.Count}");
    unstable.ForEach(u => Console.WriteLine($"  {Short(u.Commit)} {u.Test}"));

    // A test that is missing at a commit counts as failing: it cannot pass.
    bool FailsAt(string commit, string test) => failed.GetValueOrDefault((commit, test), true);
}

async Task<string> GitAsync(params string[] arguments)
{
    var (exitCode, output) = await RunAsync("git", Environment.CurrentDirectory, arguments);
    return exitCode == 0
        ? output
        : throw new InvalidOperationException($"git {string.Join(' ', arguments)}:\n{output}");
}

static string Short(string commit) => commit[..7];

static async Task<(int ExitCode, string Output)> RunAsync(
    string program,
    string folder,
    params string[] arguments
)
{
    var start = new ProcessStartInfo(program, arguments)
    {
        WorkingDirectory = folder,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
    };
    // Every commit is built with the package versions it was committed with.
    start.Environment["CI"] = "true";
    // A vulnerability reported in one of them later would stop the build.
    start.Environment["NuGetAudit"] = "false";
    using var process = Process.Start(start)!;
    var output = process.StandardOutput.ReadToEndAsync();
    var errors = process.StandardError.ReadToEndAsync();
    await process.WaitForExitAsync();
    return (process.ExitCode, await output + await errors);
}

internal sealed record TestResult(string Commit, int Run, string Test, bool Passed);
