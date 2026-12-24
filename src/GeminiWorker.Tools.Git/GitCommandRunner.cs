using System.Diagnostics;
using GeminiWorker.Core.Models;

namespace GeminiWorker.Tools.Git;

/// <summary>
/// Shared helper for running git CLI commands in a working directory.
/// </summary>
internal static class GitCommandRunner
{
    public static async Task<ToolExecutionResult> RunAsync(
        string arguments,
        string? workingDirectory,
        CancellationToken ct
    )
    {
        string workDir = string.IsNullOrWhiteSpace(workingDirectory)
            ? Directory.GetCurrentDirectory()
            : workingDirectory;

        ProcessStartInfo psi = new()
        {
            FileName = "git",
            Arguments = arguments,
            WorkingDirectory = workDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using Process process = new() { StartInfo = psi };
        process.Start();

        Task<string> outTask = process.StandardOutput.ReadToEndAsync(ct);
        Task<string> errTask = process.StandardError.ReadToEndAsync(ct);
        await process.WaitForExitAsync(ct);

        string stdout = await outTask;
        string stderr = await errTask;

        if (process.ExitCode == 0)
        {
            string output = string.IsNullOrWhiteSpace(stdout)
                ? "(clean)"
                : stdout.TrimEnd();
            return new ToolExecutionResult(true, output);
        }

        string err = string.IsNullOrWhiteSpace(stderr)
            ? stdout.TrimEnd()
            : stderr.TrimEnd();
        return new ToolExecutionResult(
            false,
            stdout.TrimEnd(),
            ErrorMessage: err
        );
    }
}
