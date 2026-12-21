using System.Runtime.InteropServices;
using System.Text.Json;

namespace Waybill.Harness;

/// <summary>The machine and the harness a trial ran on, recorded with it (preregistration §6.1, §6.5).</summary>
public sealed record TrialEnvironment
{
    public required string Host { get; init; }

    public required string Docker { get; init; }

    /// <summary>The operating system of Docker's virtual machine, and its kernel.</summary>
    public required string DockerOperatingSystem { get; init; }

    public required string Kernel { get; init; }

    public required string Architecture { get; init; }

    public required int Cpus { get; init; }

    public required long MemoryMiB { get; init; }

    /// <summary>The commit of the harness, and whether it had changes not committed.</summary>
    public required string HarnessCommit { get; init; }

    public required bool HarnessChanged { get; init; }

    /// <summary>Reads Docker's machine, and the commit of the harness in the folder given.</summary>
    public static async Task<TrialEnvironment> ReadAsync(string harness)
    {
        using var info = JsonDocument.Parse(
            await Tools.ReadAsync("docker", ["info", "--format", "{{json .}}"])
        );
        var docker = info.RootElement;
        var changes = await Tools.ReadAsync("git", ["status", "--porcelain", "--", "."], harness);
        return new TrialEnvironment
        {
            Host = RuntimeInformation.OSDescription,
            Docker = docker.GetProperty("ServerVersion").GetString()!,
            DockerOperatingSystem = docker.GetProperty("OperatingSystem").GetString()!,
            Kernel = docker.GetProperty("KernelVersion").GetString()!,
            Architecture = docker.GetProperty(nameof(Architecture)).GetString()!,
            Cpus = docker.GetProperty("NCPU").GetInt32(),
            MemoryMiB = docker.GetProperty("MemTotal").GetInt64() / (1024 * 1024),
            HarnessCommit = (await Tools.ReadAsync("git", ["rev-parse", "HEAD"], harness)).Trim(),
            HarnessChanged = changes.Trim().Length > 0,
        };
    }
}
