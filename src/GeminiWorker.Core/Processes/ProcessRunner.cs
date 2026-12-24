using System.Diagnostics;
using GeminiWorker.Core.Logging;

namespace GeminiWorker.Core.Processes;

/// <summary>
/// Default implementation of <see cref="IProcessRunner"/> using System.Process.
/// </summary>
public sealed class ProcessRunner : IProcessRunner
{
    #region Public Methods

    /// <inheritdoc />
    public async Task<ProcessRunResult> RunAsync(
        ProcessRunRequest request,
        CancellationToken ct = default
    )
    {
        bool hasStdin = request.StandardInput is not null;
        ProcessStartInfo info = BuildStartInfo(request, hasStdin);

        try
        {
            using Process? process = Process.Start(info);
            if (process is null)
            {
                string message = $"Failed to start '{request.FileName}'.";
                Log.Err(message);
                ProcessRunResult failStart = new(
                    Success: false,
                    ExitCode: -1,
                    StandardOutput: string.Empty,
                    StandardError: message
                );
                return failStart;
            }

            if (hasStdin)
            {
                await process.StandardInput.WriteAsync(request.StandardInput);
                process.StandardInput.Close();
            }

            return await AwaitProcessAsync(process, request, ct);
        }

        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }

        catch (Exception ex)
        {
            string message = $"Process error: {ex.Message}";
            Log.Err(message);
            ProcessRunResult errorResult = new(
                Success: false,
                ExitCode: -1,
                StandardOutput: string.Empty,
                StandardError: message
            );
            return errorResult;
        }
    }

    #endregion

    #region Private Helpers

    private static ProcessStartInfo BuildStartInfo(
        ProcessRunRequest request,
        bool hasStdin
    )
    {
        ProcessStartInfo info = new()
        {
            FileName = request.FileName,
            Arguments = request.Arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = hasStdin,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        string? workDir = request.WorkingDirectory;
        if (!string.IsNullOrWhiteSpace(workDir))
        {
            info.WorkingDirectory = workDir;
        }

        return info;
    }

    private static async Task<ProcessRunResult> AwaitProcessAsync(
        Process process,
        ProcessRunRequest request,
        CancellationToken ct
    )
    {
        int seconds = request.TimeoutSeconds > 0
            ? request.TimeoutSeconds
            : 30;
        TimeSpan timeout = TimeSpan.FromSeconds(seconds);
        using CancellationTokenSource timeoutCts =
            CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(timeout);

        Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync(
            timeoutCts.Token
        );
        Task<string> stderrTask = process.StandardError.ReadToEndAsync(
            timeoutCts.Token
        );

        try
        {
            await process.WaitForExitAsync(timeoutCts.Token);
            string stdout = await stdoutTask;
            string stderr = await stderrTask;
            bool ok = process.ExitCode == 0;
            ProcessRunResult result = new(
                Success: ok,
                ExitCode: process.ExitCode,
                StandardOutput: stdout,
                StandardError: stderr
            );
            return result;
        }

        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            TryKill(process);
            string message = $"Process timed out after {seconds} seconds.";
            Log.Warn(message);
            ProcessRunResult timeoutResult = new(
                Success: false,
                ExitCode: -1,
                StandardOutput: string.Empty,
                StandardError: message,
                TimedOut: true
            );
            return timeoutResult;
        }
    }

    private static void TryKill(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }

        catch (Exception ex)
        {
            Log.Warn($"Unable to terminate timed-out process: {ex.Message}");
        }
    }

    #endregion
}
