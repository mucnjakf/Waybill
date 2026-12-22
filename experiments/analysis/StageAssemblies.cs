using Waybill.Harness;

namespace Waybill.Analysis;

/// <summary>Builds the application of a final tag in Release, in a temporary worktree, and finds the assembly of every project in src.</summary>
public sealed class StageAssemblies : IAsyncDisposable
{
    private readonly Worktree worktree;

    private StageAssemblies(
        Worktree worktree,
        IReadOnlyList<string> files,
        ProjectReferences references,
        string buildOutput
    )
    {
        this.worktree = worktree;
        Files = files;
        References = references;
        BuildOutput = buildOutput;
    }

    public IReadOnlyList<string> Files { get; }

    public ProjectReferences References { get; }

    /// <summary>The folder the tag is checked out into.</summary>
    public string Folder => worktree.Folder;

    /// <summary>What the builds printed, their warnings among it.</summary>
    public string BuildOutput { get; }

    /// <param name="stage">The stage whose final tag is built.</param>
    /// <param name="properties">MSBuild properties to build it with, such as -p:Name=value.</param>
    public static async Task<StageAssemblies> OfAsync(
        Stage stage,
        params IReadOnlyList<string> properties
    )
    {
        var worktree = await Worktree.OfAsync(stage.Tag);
        var projects = Directory
            .GetFiles(Path.Combine(worktree.Folder, "src"), "*.csproj", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .ToList();
        List<string> output = [];
        // The hosts bring every project of the application with them; the gateway and the AppHost hold no module.
        foreach (
            var host in projects.Where(project =>
                Path.GetFileNameWithoutExtension(project) is var name
                && (name == "Waybill.Api" || name.EndsWith(".Service", StringComparison.Ordinal))
            )
        )
        {
            output.Add(
                await Tools.ReadAsync(
                    "dotnet",
                    [
                        "build",
                        host,
                        "--configuration",
                        "Release",
                        "--verbosity",
                        "quiet",
                        .. properties,
                    ],
                    worktree.Folder
                )
            );
        }

        return new StageAssemblies(
            worktree,
            [.. projects.Select(AssemblyOf).Where(File.Exists)],
            ProjectReferences.Of(projects),
            string.Concat(output)
        );
    }

    public ValueTask DisposeAsync() => worktree.DisposeAsync();

    private static string AssemblyOf(string project) =>
        Path.Combine(
            Path.GetDirectoryName(project)!,
            "bin",
            "Release",
            "net11.0",
            $"{Path.GetFileNameWithoutExtension(project)}.dll"
        );
}
