namespace GeminiWorker.Core.Processes;

/// <summary>
/// Parameters for executing an external OS process.
/// </summary>
/// <param name="FileName">Executable name or absolute path.</param>
/// <param name="Arguments">Command-line arguments string.</param>
/// <param name="WorkingDirectory">Optional working directory path.</param>
/// <param name="TimeoutSeconds">Maximum execution time in seconds.</param>
/// <param name="StandardInput">Optional text written to stdin.</param>
public sealed record ProcessRunRequest(
    string FileName,
    string Arguments,
    string? WorkingDirectory = null,
    int TimeoutSeconds = 30,
    string? StandardInput = null
);
