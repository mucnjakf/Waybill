using System.Diagnostics;

namespace Waybill.Harness;

/// <summary>Runs the programs the harness drives (git, docker, aspire, dotnet), with no input, and fails if one of them fails.</summary>
public static class Tools
{
    /// <summary>Runs a program and returns what it printed.</summary>
    public static async Task<string> ReadAsync(
        string program,
        IReadOnlyList<string> arguments,
        string? folder = null
    )
    {
        using var process = Start(program, arguments, folder, captured: true);
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return process.ExitCode == 0
            ? await output
            : throw Failure(program, arguments, process.ExitCode, await errors);
    }

    /// <summary>Runs a program whose output the person running the harness should see, such as a build.</summary>
    public static async Task ShowAsync(
        string program,
        IReadOnlyList<string> arguments,
        string? folder = null
    )
    {
        using var process = Start(program, arguments, folder, captured: false);
        await process.WaitForExitAsync();
        if (process.ExitCode != 0)
        {
            throw Failure(program, arguments, process.ExitCode, "see above");
        }
    }

    /// <summary>Runs a program, shows every line it prints, and hands each line to a watcher as well.</summary>
    public static async Task WatchAsync(
        string program,
        IReadOnlyList<string> arguments,
        Func<string, Task> watcher,
        string? folder = null,
        IReadOnlyDictionary<string, string>? environment = null
    )
    {
        using var process = Start(program, arguments, folder, captured: true, environment);
        var output = ForwardAsync(process.StandardOutput, Console.Out, watcher);
        var errors = ForwardAsync(process.StandardError, Console.Error, watcher);
        await Task.WhenAll(output, errors, process.WaitForExitAsync());
        if (process.ExitCode != 0)
        {
            throw Failure(program, arguments, process.ExitCode, "see above");
        }
    }

    private static async Task ForwardAsync(
        StreamReader reader,
        TextWriter shown,
        Func<string, Task> watcher
    )
    {
        while (await reader.ReadLineAsync() is { } line)
        {
            await shown.WriteLineAsync(line);
            await watcher(line);
        }
    }

    private static Process Start(
        string program,
        IReadOnlyList<string> arguments,
        string? folder,
        bool captured,
        IReadOnlyDictionary<string, string>? environment = null
    )
    {
        var start = new ProcessStartInfo(program)
        {
            WorkingDirectory = folder ?? Environment.CurrentDirectory,
            RedirectStandardInput = true,
            RedirectStandardOutput = captured,
            RedirectStandardError = captured,
            UseShellExecute = false,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        // A tag keeps its package versions. A vulnerability reported in one of them later would stop its build.
        start.Environment["NuGetAudit"] = "false";
        foreach (var (name, value) in environment ?? new Dictionary<string, string>())
        {
            start.Environment[name] = value;
        }

        var process = Process.Start(start)
            ?? throw new InvalidOperationException($"{program} could not be started.");
        process.StandardInput.Close();
        return process;
    }

    private static InvalidOperationException Failure(
        string program,
        IReadOnlyList<string> arguments,
        int code,
        string errors
    ) =>
        new(
            $"{program} {string.Join(' ', arguments)} failed with exit code {code}: {errors.Trim()}"
        );
}
