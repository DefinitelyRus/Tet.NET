using TetNet.Core.Models;

namespace TetNet.Core.Abstractions;

/// <summary>
/// Service-wide store for per-key rate-limit flags across conversations.
/// </summary>
public interface IRateLimitStore
{
    #region Methods

    /// <summary>
    /// Returns active rate-limit state for a key, or null if not limited.
    /// </summary>
    KeyRateLimitState? GetActiveLimit(string platform, string keyId);

    /// <summary>
    /// Records a rate-limit window for a key.
    /// </summary>
    void MarkLimited(
        string platform,
        string keyId,
        RateLimitKind kind,
        DateTimeOffset limitedUntilUtc,
        string? error = null
    );

    /// <summary>
    /// Clears any recorded rate-limit state for a key.
    /// </summary>
    void ClearLimit(string platform, string keyId);

    #endregion
}
