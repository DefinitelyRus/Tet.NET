namespace GeminiWorker.Core.Models;

/// <summary>
/// Represents a single message entry in an agent conversation history.
/// </summary>
/// <param name="Role">Role name such as user, model, or tool.</param>
/// <param name="Text">Optional text content of the message.</param>
/// <param name="ToolCalls">Tool calls emitted by the model turn.</param>
/// <param name="ToolName">Tool name when Role is tool.</param>
/// <param name="ToolResponse">Tool response text when Role is tool.</param>
public sealed record AgentChatMessage(
    string Role,
    string? Text = null,
    IReadOnlyList<AgentToolCall>? ToolCalls = null,
    string? ToolName = null,
    string? ToolResponse = null
);
