namespace GeminiWorker.Core.Models;

/// <summary>
/// Result returned after executing or previewing a worker tool.
/// </summary>
/// <param name="Success">True when the tool completed without error.</param>
/// <param name="Output">Primary text output or dry-run preview.</param>
/// <param name="IsDryRun">True when execution was skipped for preview.</param>
/// <param name="ErrorMessage">Optional error details on failure.</param>
public sealed record ToolExecutionResult(
    bool Success,
    string Output,
    bool IsDryRun = false,
    string? ErrorMessage = null
);
