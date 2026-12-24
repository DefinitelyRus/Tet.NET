using GeminiWorker.Core.Models;

namespace GeminiWorker.Agent.Abstractions;

/// <summary>
/// Orchestrates multi-step task execution using Gemini and worker tools.
/// </summary>
public interface IWorkerAgent
{
    #region Methods

    /// <summary>
    /// Runs a task request through the model and tool-calling loop.
    /// </summary>
    /// <param name="request">Task execution request parameters.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Structured agent execution result.</returns>
    Task<AgentRunResult> RunAsync(
        AgentRunRequest request,
        CancellationToken ct = default
    );

    #endregion
}
