using GeminiWorker.Core.Models;

namespace GeminiWorker.Core.Models;

/// <summary>
/// Single task item in a batch execution request.
/// </summary>
/// <param name="Prompt">Task prompt to execute.</param>
/// <param name="Id">Optional caller-assigned identifier.</param>
/// <param name="Model">Optional model override for this item.</param>
/// <param name="Personality">
/// Optional personality override for this item.
/// </param>
/// <param name="WorkingDirectory">
/// Optional working directory override.
/// </param>
/// <param name="ApiKeyId">Optional API key entry ID override.</param>
/// <param name="TimeoutSeconds">Optional per-task timeout in seconds.</param>
public sealed record BatchRunItem(
    string Prompt,
    string? Id = null,
    string? Model = null,
    string? Personality = null,
    string? WorkingDirectory = null,
    string? ApiKeyId = null,
    int? TimeoutSeconds = null
);

/// <summary>
/// Request parameters for executing multiple agent tasks in parallel.
/// </summary>
/// <param name="Items">Ordered list of tasks to execute.</param>
/// <param name="MaxConcurrency">
/// Maximum number of concurrent tasks (minimum 1).
/// </param>
/// <param name="DefaultTimeoutSeconds">
/// Default per-task timeout in seconds (0 or null for none).
/// </param>
/// <param name="SafetyMode">
/// Safety mode applied to all tasks in the batch.
/// </param>
/// <param name="DefaultModel">
/// Default model override when an item does not specify one.
/// </param>
/// <param name="DefaultPersonality">
/// Default personality override when an item does not specify one.
/// </param>
/// <param name="DefaultWorkingDirectory">
/// Default working directory when an item does not specify one.
/// </param>
/// <param name="DefaultApiKeyId">
/// Default API key ID when an item does not specify one.
/// </param>
public sealed record BatchRunRequest(
    IReadOnlyList<BatchRunItem> Items,
    int MaxConcurrency = 4,
    int? DefaultTimeoutSeconds = null,
    SafetyMode SafetyMode = SafetyMode.Standard,
    string? DefaultModel = null,
    string? DefaultPersonality = null,
    string? DefaultWorkingDirectory = null,
    string? DefaultApiKeyId = null
);

/// <summary>
/// Outcome of a single item in a batch execution.
/// </summary>
/// <param name="Index">Zero-based index of the item in the request.</param>
/// <param name="Id">Caller-assigned identifier, if provided.</param>
/// <param name="Prompt">Original prompt text.</param>
/// <param name="Success">True when the task completed without error.</param>
/// <param name="FinalText">Final model response text on success.</param>
/// <param name="ErrorMessage">Error or timeout message on failure.</param>
/// <param name="ElapsedMs">Elapsed execution time in milliseconds.</param>
/// <param name="Usage">Optional token usage for this item.</param>
public sealed record BatchItemResult(
    int Index,
    string? Id,
    string Prompt,
    bool Success,
    string FinalText,
    string? ErrorMessage,
    long ElapsedMs,
    TokenUsage? Usage = null
);

/// <summary>
/// Aggregated result of a batch execution run.
/// </summary>
/// <param name="TotalCount">Total number of tasks in the batch.</param>
/// <param name="SucceededCount">Number of tasks that succeeded.</param>
/// <param name="FailedCount">Number of tasks that failed or timed out.</param>
/// <param name="ElapsedMs">
/// Total wall-clock time for the batch in milliseconds.
/// </param>
/// <param name="Results">Per-item results in original request order.</param>
/// <param name="TotalUsage">
/// Optional aggregated token usage across all items.
/// </param>
public sealed record BatchRunResult(
    int TotalCount,
    int SucceededCount,
    int FailedCount,
    long ElapsedMs,
    IReadOnlyList<BatchItemResult> Results,
    TokenUsage? TotalUsage = null
);
