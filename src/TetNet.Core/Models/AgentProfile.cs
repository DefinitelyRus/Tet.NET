namespace TetNet.Core.Models;

/// <summary>
/// Programmatic behavior profile controlling model selection, API key
/// routing, and rate-limit handling.
/// </summary>
public sealed class AgentProfile
{
    #region Properties

    /// <summary>
    /// Profile identifier (e.g. budgie, parrot, maya).
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Model identifier to use for this profile.
    /// </summary>
    public string Model { get; set; } = "gemini-3.5-flash-lite";

    /// <summary>
    /// Primary API key entry ID (e.g. free or default).
    /// </summary>
    public string PrimaryKeyId { get; set; } = "default";

    /// <summary>
    /// Optional fallback API key entry ID when primary is rate-limited.
    /// </summary>
    public string? FallbackKeyId { get; set; }

    /// <summary>
    /// Seconds to wait on a 1-minute rate limit before retrying.
    /// </summary>
    public int MinuteLimitWaitSeconds { get; set; } = 60;

    /// <summary>
    /// Hours between retries when awaiting a day-long rate limit.
    /// </summary>
    public int DayLimitRetryHours { get; set; } = 3;

    /// <summary>
    /// Whether this profile is preferred for private repositories or PII.
    /// </summary>
    public bool PreferForPrivate { get; set; }

    #endregion
}
