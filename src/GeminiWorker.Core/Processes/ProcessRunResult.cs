namespace GeminiWorker.Core.Processes;

/// <summary>
/// Result returned after executing an external OS process.
/// </summary>
/// <param name="Success">True when exit code is zero without error.</param>
/// <param name="ExitCode">Process exit code, or -1 on start failure.</param>
/// <param name="StandardOutput">Captured stdout text.</param>
/// <param name="StandardError">Captured stderr text.</param>
/// <param name="TimedOut">True if the process exceeded its timeout.</param>
public sealed record ProcessRunResult(
    bool Success,
    int ExitCode,
    string StandardOutput,
    string StandardError,
    bool TimedOut = false
);
