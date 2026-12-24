namespace GeminiWorker.Core.Models;

/// <summary>
/// Describes a tool action awaiting safety policy evaluation.
/// </summary>
/// <param name="ToolName">Unique name of the tool being invoked.</param>
/// <param name="ActionSummary">Human-readable description of action.</param>
/// <param name="Mode">Active safety evaluation mode.</param>
/// <param name="RequiresSafetyCheck">True for mutating/external tools.</param>
public sealed record SafetyCheckRequest(
    string ToolName,
    string ActionSummary,
    SafetyMode Mode,
    bool RequiresSafetyCheck
);
