namespace GeminiWorker.Core.Models;

/// <summary>
/// Outcome produced by evaluating a tool action against safety rules.
/// </summary>
/// <param name="Allowed">True when execution may proceed.</param>
/// <param name="IsDryRun">True when blocked for dry-run preview.</param>
/// <param name="Reason">Explanation or dry-run preview text.</param>
public sealed record SafetyDecision(
    bool Allowed,
    bool IsDryRun,
    string Reason
);
