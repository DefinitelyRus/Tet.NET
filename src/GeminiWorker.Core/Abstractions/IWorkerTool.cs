using System.Text.Json;
using GeminiWorker.Core.Models;

namespace GeminiWorker.Core.Abstractions;

/// <summary>
/// Defines a capability tool that can be invoked by the agent or MCP.
/// </summary>
public interface IWorkerTool
{
    #region Properties

    /// <summary>
    /// Unique identifier exposed to Gemini and MCP clients.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Concise description of what the tool does.
    /// </summary>
    string Description { get; }

    /// <summary>
    /// True when the tool mutates state or runs external actions.
    /// </summary>
    bool RequiresSafetyCheck { get; }

    /// <summary>
    /// JSON Schema describing accepted argument properties.
    /// </summary>
    JsonElement ParametersSchema { get; }

    #endregion

    #region Methods

    /// <summary>
    /// Builds a readable preview string for safety checks and dry-runs.
    /// </summary>
    /// <param name="arguments">JSON arguments passed to the tool.</param>
    /// <returns>Human-readable summary of the planned action.</returns>
    string DescribeAction(JsonElement arguments);

    /// <summary>
    /// Executes the tool using the supplied JSON arguments.
    /// </summary>
    /// <param name="arguments">JSON arguments passed to the tool.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Execution result containing status and output.</returns>
    Task<ToolExecutionResult> ExecuteAsync(
        JsonElement arguments,
        CancellationToken ct = default
    );

    #endregion
}
