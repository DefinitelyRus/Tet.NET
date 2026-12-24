using GeminiWorker.Core.Abstractions;
using GeminiWorker.Core.Models;
using GeminiWorker.Core.Safety;

namespace GeminiWorker.Tests;

/// <summary>
/// Unit tests verifying <see cref="PatternSafetyPolicy"/> behavior.
/// </summary>
public sealed class SafetyPolicyTests
{
    #region Helper Types

    private sealed class FixedPrompt : IConfirmationPrompt
    {
        private readonly bool _result;

        public FixedPrompt(bool result)
        {
            _result = result;
        }

        public Task<bool> ConfirmAsync(
            string toolName,
            string actionSummary,
            CancellationToken ct = default
        )
        {
            return Task.FromResult(_result);
        }
    }

    #endregion

    #region Tests

    /// <summary>
    /// Verifies DryRun returns preview without allowing execution.
    /// </summary>
    [Fact]
    public async Task EvaluateAsync_DryRun_BlocksAndMarksDryRun()
    {
        WorkerConfig config = new();
        PatternSafetyPolicy policy = new(config, new FixedPrompt(true));
        SafetyCheckRequest request = new(
            ToolName: "shell_execute",
            ActionSummary: "echo hi",
            Mode: SafetyMode.DryRun,
            RequiresSafetyCheck: true
        );

        SafetyDecision decision = await policy.EvaluateAsync(request);

        Assert.False(decision.Allowed);
        Assert.True(decision.IsDryRun);
        Assert.Contains("[DRY-RUN]", decision.Reason);
    }

    /// <summary>
    /// Verifies blocklist denies actions even in AutoApprove mode.
    /// </summary>
    [Fact]
    public async Task EvaluateAsync_Blocklist_DeniesInAutoApprove()
    {
        WorkerConfig config = new()
        {
            BlockedPatterns = ["shutdown\\b"]
        };
        PatternSafetyPolicy policy = new(config, new FixedPrompt(true));
        SafetyCheckRequest request = new(
            ToolName: "shell_execute",
            ActionSummary: "shutdown /r",
            Mode: SafetyMode.AutoApprove,
            RequiresSafetyCheck: true
        );

        SafetyDecision decision = await policy.EvaluateAsync(request);

        Assert.False(decision.Allowed);
        Assert.False(decision.IsDryRun);
    }

    /// <summary>
    /// Verifies Unrestricted mode bypasses blocklist rules.
    /// </summary>
    [Fact]
    public async Task EvaluateAsync_Unrestricted_BypassesBlocklist()
    {
        WorkerConfig config = new()
        {
            BlockedPatterns = ["shutdown\\b"]
        };
        PatternSafetyPolicy policy = new(config, new FixedPrompt(false));
        SafetyCheckRequest request = new(
            ToolName: "shell_execute",
            ActionSummary: "shutdown /r",
            Mode: SafetyMode.Unrestricted,
            RequiresSafetyCheck: true
        );

        SafetyDecision decision = await policy.EvaluateAsync(request);

        Assert.True(decision.Allowed);
    }

    /// <summary>
    /// Verifies Standard mode allows allowlisted commands without prompt.
    /// </summary>
    [Fact]
    public async Task EvaluateAsync_Allowlist_AllowsInStandardMode()
    {
        WorkerConfig config = new()
        {
            AllowedPatterns = ["^echo\\b"]
        };
        PatternSafetyPolicy policy = new(config, new FixedPrompt(false));
        SafetyCheckRequest request = new(
            ToolName: "shell_execute",
            ActionSummary: "echo hello",
            Mode: SafetyMode.Standard,
            RequiresSafetyCheck: true
        );

        SafetyDecision decision = await policy.EvaluateAsync(request);

        Assert.True(decision.Allowed);
    }

    /// <summary>
    /// Verifies Standard mode respects denial from confirmation prompt.
    /// </summary>
    [Fact]
    public async Task EvaluateAsync_StandardDenied_ReturnsNotAllowed()
    {
        WorkerConfig config = new();
        PatternSafetyPolicy policy = new(config, new FixedPrompt(false));
        SafetyCheckRequest request = new(
            ToolName: "shell_execute",
            ActionSummary: "dotnet build",
            Mode: SafetyMode.Standard,
            RequiresSafetyCheck: true
        );

        SafetyDecision decision = await policy.EvaluateAsync(request);

        Assert.False(decision.Allowed);
        Assert.False(decision.IsDryRun);
    }

    #endregion
}
