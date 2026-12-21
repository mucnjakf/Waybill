namespace Waybill.Harness;

/// <summary>A tag checked out into a temporary folder of its own, removed again when disposed. The main checkout is never touched.</summary>
public sealed class Worktree : IAsyncDisposable
{
    private Worktree(string folder, string commit)
    {
        Folder = folder;
        Commit = commit;
    }

    public string Folder { get; }

    /// <summary>The commit the tag points to.</summary>
    public string Commit { get; }

    public static async Task<Worktree> OfAsync(string tag)
    {
        var commit = (await Tools.ReadAsync("git", ["rev-parse", $"{tag}^{{commit}}"])).Trim();
        // Short, because a build leaves paths deep enough to pass the 260 characters Windows allows by default.
        var folder = Path.Combine(Path.GetTempPath(), $"wbh-{Guid.NewGuid().ToString("N")[..8]}");
        await Tools.ReadAsync("git", ["worktree", "add", "--detach", folder, commit]);
        return new Worktree(folder, commit);
    }

    public async ValueTask DisposeAsync() =>
        await Tools.ReadAsync(
            "git",
            ["-c", "core.longpaths=true", "worktree", "remove", "--force", Folder]
        );
}
