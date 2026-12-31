namespace TetNet.Core.Models;

/// <summary>
/// Kind of rate limit hit by an API key.
/// </summary>
public enum RateLimitKind
{
    /// <summary>1-minute rate limit.</summary>
    Minute,
    /// <summary>Day-long rate limit.</summary>
    Day
}

/// <summary>
/// Service-wide rate-limit state for a specific platform and key ID.
/// </summary>
public sealed class KeyRateLimitState
{
    #region Properties

    /// <summary>
    /// Platform identifier (e.g. gemini).
    /// </summary>
    public string Platform { get; set; } = string.Empty;

    /// <summary>
    /// Key entry ID (e.g. free, default).
    /// </summary>
    public string KeyId { get; set; } = string.Empty;

    /// <summary>
    /// Whether the limit is per-minute or per-day.
    /// </summary>
    public RateLimitKind LimitKind { get; set; }

    /// <summary>
    /// UTC timestamp when the rate limit is expected to lift.
    /// </summary>
    public DateTimeOffset LimitedUntilUtc { get; set; }

    /// <summary>
    /// Last error message recorded when the limit was hit.
    /// </summary>
    public string? LastError { get; set; }

    #endregion
}
