namespace GeminiWorker.Tools.Shell;

/// <summary>
/// Parameters for executing a shell command via <see cref="ShellExecuteTool"/>.
/// </summary>
/// <param name="Command">Command text to run.</param>
/// <param name="Shell">Shell type: pwsh, cmd, or sh.</param>
/// <param name="WorkingDirectory">Optional working directory.</param>
/// <param name="TimeoutSeconds">Timeout in seconds.</param>
public sealed record ShellExecuteRequest(
    string Command,
    string Shell,
    string? WorkingDirectory = null,
    int TimeoutSeconds = 30
);
