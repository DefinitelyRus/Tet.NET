namespace GeminiWorker.Core.Models;

/// <summary>
/// Input request for executing a task through the worker agent.
/// </summary>
/// <param name="Prompt">User or caller prompt text.</param>
/// <param name="Model">Optional Gemini model override.</param>
/// <param name="Personality">Optional personality preset override.</param>
/// <param name="SafetyMode">Safety policy mode for tool execution.</param>
/// <param name="WorkingDirectory">Optional working directory path.</param>
/// <param name="ApiKeyId">Optional API key entry ID override.</param>
public sealed record AgentRunRequest(
    string Prompt,
    string? Model = null,
    string? Personality = null,
    SafetyMode SafetyMode = SafetyMode.Standard,
    string? WorkingDirectory = null,
    string? ApiKeyId = null
);
