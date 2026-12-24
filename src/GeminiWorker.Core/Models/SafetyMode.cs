namespace GeminiWorker.Core.Models;

/// <summary>
/// Controls how safety checks are applied before running tools.
/// </summary>
public enum SafetyMode
{
    /// <summary>
    /// Allows allowlisted patterns and prompts before other actions.
    /// </summary>
    Standard,

    /// <summary>
    /// Approves actions automatically unless matched by a blocklist rule.
    /// </summary>
    AutoApprove,

    /// <summary>
    /// Previews planned actions without executing side effects.
    /// </summary>
    DryRun,

    /// <summary>
    /// Bypasses allowlist and blocklist checks completely.
    /// </summary>
    Unrestricted
}
