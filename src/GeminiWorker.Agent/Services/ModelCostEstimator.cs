using GeminiWorker.Core.Models;

namespace GeminiWorker.Agent.Services;

/// <summary>
/// Estimates pay-as-you-go USD cost for known Gemini models.
/// </summary>
public static class ModelCostEstimator
{
    #region Public Methods

    /// <summary>
    /// Computes estimated USD cost for <paramref name="model"/> and
    /// <paramref name="usage"/>, or null if the model pricing is unknown.
    /// </summary>
    /// <param name="model">Gemini model identifier.</param>
    /// <param name="usage">Token usage counts.</param>
    /// <returns>Estimated cost in USD, or null.</returns>
    public static decimal? EstimateUsd(string model, TokenUsage? usage)
    {
        if (usage is null || string.IsNullOrWhiteSpace(model))
        {
            return null;
        }

        (decimal inputPerMillion, decimal outputPerMillion)? rates =
            GetRatesPerMillion(model);
        if (rates is null)
        {
            return null;
        }

        decimal inputCost =
            (usage.InputTokens / 1_000_000m) * rates.Value.inputPerMillion;
        decimal outputCost =
            (usage.OutputTokens / 1_000_000m) * rates.Value.outputPerMillion;
        return Math.Round(inputCost + outputCost, 8);
    }

    #endregion

    #region Private Helpers

    private static (decimal Input, decimal Output)? GetRatesPerMillion(
        string model
    )
    {
        string normalized = model.Trim().ToLowerInvariant();
        if (normalized.Contains("gemini-2.5-pro", StringComparison.Ordinal))
        {
            return (1.25m, 10.00m);
        }

        if (
            normalized.Contains(
                "gemini-2.5-flash-lite",
                StringComparison.Ordinal
            )
        )
        {
            return (0.10m, 0.40m);
        }

        if (normalized.Contains("gemini-2.5-flash", StringComparison.Ordinal))
        {
            return (0.15m, 0.60m);
        }

        if (normalized.Contains("gemini-2.0-flash", StringComparison.Ordinal))
        {
            return (0.10m, 0.40m);
        }

        return null;
    }

    #endregion
}
