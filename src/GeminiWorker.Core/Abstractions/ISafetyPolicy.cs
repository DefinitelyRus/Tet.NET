using GeminiWorker.Core.Models;

namespace GeminiWorker.Core.Abstractions;

/// <summary>
/// Evaluates whether a tool invocation is permitted under active rules.
/// </summary>
public interface ISafetyPolicy
{
    #region Methods

    /// <summary>
    /// Evaluates a proposed tool action and returns an allow/deny decision.
    /// </summary>
    /// <param name="request">Safety evaluation request details.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Policy decision for the action.</returns>
    Task<SafetyDecision> EvaluateAsync(
        SafetyCheckRequest request,
        CancellationToken ct = default
    );

    #endregion
}
