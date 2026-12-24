namespace GeminiWorker.Core.Models;

/// <summary>
/// Audit record of a single tool invocation during an agent run.
/// </summary>
/// <param name="ToolName">Name of the invoked tool.</param>
/// <param name="ArgumentsJson">Serialized JSON arguments string.</param>
/// <param name="Success">True when execution succeeded.</param>
/// <param name="IsDryRun">True when intercepted as a dry-run preview.</param>
/// <param name="Output">Captured tool output or error message.</param>
public sealed record ToolCallRecord(
    string ToolName,
    string ArgumentsJson,
    bool Success,
    bool IsDryRun,
    string Output
);
