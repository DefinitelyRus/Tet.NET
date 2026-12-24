using GeminiWorker.Agent.Services;
using GeminiWorker.Core.Models;
using Xunit;

namespace GeminiWorker.Tests;

/// <summary>
/// Unit tests for token usage accumulation and model cost estimation.
/// </summary>
public sealed class TokenUsageTests
{
    /// <summary>
    /// Verifies that TokenUsage.Add sums counts and costs.
    /// </summary>
    [Fact]
    public void Add_SumsCountsAndCosts()
    {
        TokenUsage first = new(100, 50, 150, 0.001m);
        TokenUsage second = new(200, 100, 300, 0.002m);

        TokenUsage combined = first.Add(second);

        Assert.Equal(300, combined.InputTokens);
        Assert.Equal(150, combined.OutputTokens);
        Assert.Equal(450, combined.TotalTokens);
        Assert.Equal(0.003m, combined.EstimatedCostUsd);
    }

    /// <summary>
    /// Verifies that ModelCostEstimator computes USD for known models.
    /// </summary>
    [Fact]
    public void EstimateUsd_ReturnsExpectedCostForKnownModel()
    {
        TokenUsage usage = new(1_000_000, 1_000_000, 2_000_000);
        decimal? cost = ModelCostEstimator.EstimateUsd(
            "gemini-2.5-flash",
            usage
        );

        Assert.Equal(0.75m, cost);
        Assert.Null(ModelCostEstimator.EstimateUsd("unknown-model", usage));
    }
}
