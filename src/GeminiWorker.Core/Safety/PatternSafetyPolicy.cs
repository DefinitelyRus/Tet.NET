using System.Text.RegularExpressions;
using GeminiWorker.Core.Abstractions;
using GeminiWorker.Core.Logging;
using GeminiWorker.Core.Models;

namespace GeminiWorker.Core.Safety;

/// <summary>
/// Evaluates tool actions using allowlist, blocklist, and safety mode rules.
/// </summary>
public sealed class PatternSafetyPolicy : ISafetyPolicy
{
    #region Fields

    private readonly WorkerConfig _config;
    private readonly IConfirmationPrompt _prompt;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of <see cref="PatternSafetyPolicy"/>.
    /// </summary>
    /// <param name="config">Active worker configuration.</param>
    /// <param name="prompt">Confirmation prompt for Standard mode.</param>
    public PatternSafetyPolicy(
        WorkerConfig config,
        IConfirmationPrompt prompt
    )
    {
        _config = config;
        _prompt = prompt;
    }

    #endregion

    #region Public Methods

    /// <inheritdoc />
    public async Task<SafetyDecision> EvaluateAsync(
        SafetyCheckRequest request,
        CancellationToken ct = default
    )
    {
        if (request.Mode == SafetyMode.DryRun && request.RequiresSafetyCheck)
        {
            string preview =
                $"[DRY-RUN] Would execute {request.ToolName}: " +
                request.ActionSummary;
            SafetyDecision dryRunDecision = new(
                Allowed: false,
                IsDryRun: true,
                Reason: preview
            );
            return dryRunDecision;
        }

        if (!request.RequiresSafetyCheck)
        {
            SafetyDecision safeToolDecision = new(
                Allowed: true,
                IsDryRun: false,
                Reason: "Read-only tool allowed."
            );
            return safeToolDecision;
        }

        if (request.Mode == SafetyMode.Unrestricted)
        {
            SafetyDecision unrestrictedDecision = new(
                Allowed: true,
                IsDryRun: false,
                Reason: "Unrestricted mode enabled."
            );
            return unrestrictedDecision;
        }

        string? blocked = MatchFirst(
            request.ActionSummary,
            _config.BlockedPatterns
        );
        if (blocked is not null)
        {
            string message =
                $"Blocked by safety pattern '{blocked}' for {request.ToolName}.";
            Log.Warn(message);
            SafetyDecision blockedDecision = new(
                Allowed: false,
                IsDryRun: false,
                Reason: message
            );
            return blockedDecision;
        }

        if (request.Mode == SafetyMode.AutoApprove)
        {
            SafetyDecision autoDecision = new(
                Allowed: true,
                IsDryRun: false,
                Reason: "Auto-approved."
            );
            return autoDecision;
        }

        string? allowed = MatchFirst(
            request.ActionSummary,
            _config.AllowedPatterns
        );
        if (allowed is not null)
        {
            SafetyDecision allowlistDecision = new(
                Allowed: true,
                IsDryRun: false,
                Reason: $"Allowed by pattern '{allowed}'."
            );
            return allowlistDecision;
        }

        bool approved = await _prompt.ConfirmAsync(
            request.ToolName,
            request.ActionSummary,
            ct
        );
        string reason = approved
            ? "Approved by user."
            : "Denied by confirmation prompt.";
        SafetyDecision promptDecision = new(
            Allowed: approved,
            IsDryRun: false,
            Reason: reason
        );
        return promptDecision;
    }

    #endregion

    #region Private Helpers

    private static string? MatchFirst(
        string text,
        IReadOnlyList<string> patterns
    )
    {
        foreach (string pattern in patterns)
        {
            if (string.IsNullOrWhiteSpace(pattern)) continue;

            try
            {
                bool isMatch = Regex.IsMatch(
                    text,
                    pattern,
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
                );
                if (isMatch) return pattern;
            }

            catch (ArgumentException)
            {
                bool contains = text.Contains(
                    pattern,
                    StringComparison.OrdinalIgnoreCase
                );
                if (contains) return pattern;
            }
        }

        return null;
    }

    #endregion
}
