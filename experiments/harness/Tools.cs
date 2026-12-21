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

    private static Process Start(
        string program,
        IReadOnlyList<string> arguments,
        string? folder,
        bool captured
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
