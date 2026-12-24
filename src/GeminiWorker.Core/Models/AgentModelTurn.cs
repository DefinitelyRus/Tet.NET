namespace GeminiWorker.Core.Models;

/// <summary>
/// Normalized output produced by one Gemini model generation turn.
/// </summary>
/// <param name="Text">Assistant text response, if any.</param>
/// <param name="ToolCalls">Tool calls requested during this turn.</param>
/// <param name="Usage">Optional token usage reported for this turn.</param>
public sealed record AgentModelTurn(
    string? Text,
    IReadOnlyList<AgentToolCall> ToolCalls,
    TokenUsage? Usage = null
);
