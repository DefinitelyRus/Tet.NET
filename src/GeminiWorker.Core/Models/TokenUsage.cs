namespace GeminiWorker.Core.Models;

/// <summary>
/// Token usage and estimated cost for a model turn or full agent run.
/// </summary>
/// <param name="InputTokens">Number of prompt/input tokens.</param>
/// <param name="OutputTokens">Number of candidate/output tokens.</param>
/// <param name="TotalTokens">Total tokens reported by the API.</param>
/// <param name="EstimatedCostUsd">
/// Optional estimated cost in USD for known models.
/// </param>
public sealed record TokenUsage(
    int InputTokens,
    int OutputTokens,
    int TotalTokens,
    decimal? EstimatedCostUsd = null
)
{
    /// <summary>
    /// Combines two <see cref="TokenUsage"/> instances by summing counts.
    /// </summary>
    /// <param name="other">Other usage to add, if any.</param>
    /// <returns>Combined token usage.</returns>
    public TokenUsage Add(TokenUsage? other)
    {
        if (other is null) return this;

        decimal? cost =
            EstimatedCostUsd.HasValue || other.EstimatedCostUsd.HasValue
                ? (EstimatedCostUsd ?? 0m) + (other.EstimatedCostUsd ?? 0m)
                : null;

        return new TokenUsage(
            InputTokens: InputTokens + other.InputTokens,
            OutputTokens: OutputTokens + other.OutputTokens,
            TotalTokens: TotalTokens + other.TotalTokens,
            EstimatedCostUsd: cost
        );
    }
}
