using System.Text.Json;

namespace GeminiWorker.Core.Models;

/// <summary>
/// Represents a single tool call requested by the Gemini model.
/// </summary>
/// <param name="Name">Name of the tool to execute.</param>
/// <param name="Arguments">JSON object containing tool arguments.</param>
/// <param name="CallId">Optional identifier supplied by the model.</param>
/// <param name="ThoughtSignature">Optional thought signature bytes.</param>
public sealed record AgentToolCall(
    string Name,
    JsonElement Arguments,
    string? CallId = null,
    byte[]? ThoughtSignature = null
);
