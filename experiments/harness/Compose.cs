using System.Text.Json.Nodes;

namespace Waybill.Harness;

/// <summary>Docker Compose for one stage: its own project name, the tag's Compose file, and the harness's second file on top.</summary>
public sealed class Compose(Stage stage, StageFiles files)
{
    /// <summary>The stage as its tag describes it, without the harness's file: every service, with its variables filled in.</summary>
    public async Task<JsonObject> ModelAsync()
    {
        var json = await Tools.ReadAsync("docker", [.. Base([]), "config", "--format", "json"]);
        return JsonNode.Parse(json)?.AsObject()
            ?? throw new InvalidDataException("docker compose config printed no model.");
    }

    /// <summary>Starts the given services, or all of them, and returns once every one is healthy.</summary>
    public Task UpAsync(IReadOnlyList<string> extraFiles, IReadOnlyList<string> services) =>
        Tools.ShowAsync(
            "docker",
            [.. Base([files.Overlay, .. extraFiles]), "up", "--detach", "--wait", .. services]
        );

    /// <summary>Stops and removes the stage's containers and the broker's volume. The data volume stays: it is not Compose's.</summary>
    public async Task DownAsync()
    {
        File.Delete(files.Fresh);
        await Tools.ShowAsync(
            "docker",
            ["compose", "--project-name", stage.Project, "down", "--volumes", "--remove-orphans"]
        );
    }

    /// <summary>Runs a command in a running service's container and returns what it printed.</summary>
    public Task<string> ExecAsync(string service, IReadOnlyList<string> command) =>
        Tools.ReadAsync("docker", [.. Base([files.Overlay]), "exec", "-T", service, .. command]);

    /// <summary>Stops one service, so that it finishes what it writes.</summary>
    public Task StopAsync(string service) =>
        Tools.ReadAsync("docker", [.. Base([files.Overlay]), "stop", service]);

    /// <summary>Copies a folder out of a service's container, running or stopped.</summary>
    public Task CopyOutAsync(string service, string folder, string target) =>
        Tools.ReadAsync(
            "docker",
            [.. Base([files.Overlay]), "cp", $"{service}:{folder}/.", target]
        );

    /// <summary>Runs a query in the stage's database and returns its rows as CSV, without a header.</summary>
    public Task<string> QueryAsync(string database, string sql) =>
        Tools.ReadAsync(
            "docker",
            [
                .. Base([files.Overlay]),
                "exec",
                "-T",
                "--env",
                $"PGPASSWORD={EnvFile.Read(files.Env)["POSTGRES_PASSWORD"]}",
                Stage.Postgres,
                "psql",
                "--username",
                "postgres",
                "--dbname",
                database,
                "--no-psqlrc",
                "--quiet",
                "--command",
                $"COPY ({sql}) TO STDOUT WITH (FORMAT csv)",
            ]
        );

    /// <summary>The network the stage's containers share, for a load generator that runs beside them.</summary>
    public async Task<string> NetworkAsync()
    {
        var networks = (await ModelAsync())["networks"]?.AsObject();
        return networks
            ?.Select(network => network.Value?["name"]?.GetValue<string>())
            .FirstOrDefault()
            ?? throw new InvalidDataException($"{stage.Id} has no network.");
    }

    public Task<string> StatusAsync() =>
        Tools.ReadAsync(
            "docker",
            [
                .. Base([files.Overlay]),
                "ps",
                "--format",
                "table {{.Service}}\t{{.State}}\t{{.Status}}",
            ]
        );

    private List<string> Base(IReadOnlyList<string> extraFiles)
    {
        List<string> arguments =
        [
            "compose",
            "--project-name",
            stage.Project,
            "--file",
            files.Compose,
        ];
        foreach (var file in extraFiles)
        {
            arguments.AddRange(["--file", file]);
        }

        arguments.AddRange(["--env-file", files.Env]);
        return arguments;
    }
}
