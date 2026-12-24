using GeminiWorker.Core.Abstractions;
using GeminiWorker.Core.Models;

namespace GeminiWorker.Agent.Abstractions;

/// <summary>
/// Abstraction over the Gemini API client for testable agent turns.
/// </summary>
public interface IGeminiClientAdapter
{
    #region Methods

    /// <summary>
    /// Generates the next model turn given history, instructions, and tools.
    /// </summary>
    /// <param name="model">Target Gemini model identifier.</param>
    /// <param name="systemInstruction">Personality system prompt text.</param>
    /// <param name="messages">Conversation history messages.</param>
    /// <param name="tools">Tools available for function calling.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Normalized model turn containing text or tool calls.</returns>
    Task<AgentModelTurn> GenerateTurnAsync(
        string model,
        string systemInstruction,
        IReadOnlyList<AgentChatMessage> messages,
        IReadOnlyList<IWorkerTool> tools,
        CancellationToken ct = default
    );

    #endregion
}
