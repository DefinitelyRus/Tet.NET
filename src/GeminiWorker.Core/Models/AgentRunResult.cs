namespace GeminiWorker.Core.Models;

/// <summary>
/// Final outcome returned after completing a worker agent run.
/// </summary>
/// <param name="Success">True when the run finished without error.</param>
/// <param name="FinalText">Final textual answer from the agent.</param>
/// <param name="ModelUsed">Gemini model identifier that executed.</param>
/// <param name="PersonalityUsed">Personality preset name applied.</param>
/// <param name="ToolCalls">Recorded tool invocations during the run.</param>
/// <param name="ErrorMessage">Optional error details on failure.</param>
/// <param name="Usage">Optional accumulated token usage and cost.</param>
public sealed record AgentRunResult(
    bool Success,
    string FinalText,
    string ModelUsed,
    string PersonalityUsed,
    IReadOnlyList<ToolCallRecord> ToolCalls,
    string? ErrorMessage = null,
    TokenUsage? Usage = null
);
