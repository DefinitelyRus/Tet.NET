using TetNet.Core.Abstractions;
using TetNet.Core.Models;

namespace TetNet.Core.Services;

/// <summary>
/// Resolves key selection and rate-limit wait/fallback behavior for an
/// <see cref="AgentProfile"/>.
/// </summary>
public sealed class ProfiledAgentRunner
{
    #region Fields

    private readonly IRateLimitStore _rateLimitStore;

    #endregion

    #region Constructors

    /// <summary>
    /// Creates a new <see cref="ProfiledAgentRunner"/>.
    /// </summary>
    public ProfiledAgentRunner(IRateLimitStore rateLimitStore)
    {
        _rateLimitStore = rateLimitStore;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Selects the active key ID for <paramref name="profile"/> based on
    /// service-wide rate-limit state. Returns null if no key is available
    /// without waiting.
    /// </summary>
    public string? SelectKeyId(AgentProfile profile, string platform = "gemini")
    {
        KeyRateLimitState? primaryLimit = _rateLimitStore.GetActiveLimit(
            platform,
            profile.PrimaryKeyId
        );
        if (primaryLimit is null)
        {
            return profile.PrimaryKeyId;
        }

        if (!string.IsNullOrWhiteSpace(profile.FallbackKeyId))
        {
            KeyRateLimitState? fallbackLimit = _rateLimitStore.GetActiveLimit(
                platform,
                profile.FallbackKeyId
            );
            if (fallbackLimit is null)
            {
                return profile.FallbackKeyId;
            }
        }

        return null;
    }

    /// <summary>
    /// Records a rate-limit event for <paramref name="keyId"/> and returns
    /// whether the caller should wait and retry.
    /// </summary>
    public bool HandleRateLimit(
        AgentProfile profile,
        string platform,
        string keyId,
        RateLimitKind kind,
        bool awaitRateLimit,
        out TimeSpan waitDuration,
        out string userMessage
    )
    {
        DateTimeOffset until = kind == RateLimitKind.Minute
            ? DateTimeOffset.UtcNow.AddSeconds(profile.MinuteLimitWaitSeconds)
            : DateTimeOffset.UtcNow.AddHours(profile.DayLimitRetryHours);

        _rateLimitStore.MarkLimited(platform, keyId, kind, until);

        if (!string.IsNullOrWhiteSpace(profile.FallbackKeyId) &&
            !string.Equals(
                keyId,
                profile.FallbackKeyId,
                StringComparison.OrdinalIgnoreCase
            ))
        {
            waitDuration = TimeSpan.Zero;
            userMessage =
                $"Primary key '{keyId}' hit {kind} rate limit; " +
                $"switching to '{profile.FallbackKeyId}'.";
            return true;
        }

        if (kind == RateLimitKind.Minute)
        {
            waitDuration = TimeSpan.FromSeconds(profile.MinuteLimitWaitSeconds);
            userMessage =
                $"Key '{keyId}' hit 1-minute rate limit; " +
                $"waiting {profile.MinuteLimitWaitSeconds}s.";
            return true;
        }

        if (awaitRateLimit)
        {
            waitDuration = TimeSpan.FromHours(profile.DayLimitRetryHours);
            userMessage =
                $"Key '{keyId}' hit day-long rate limit; " +
                $"retrying in {profile.DayLimitRetryHours}h.";
            return true;
        }

        waitDuration = TimeSpan.Zero;
        userMessage =
            $"Profile '{profile.Name}' hit day-long rate limit on '{keyId}'. " +
            "Switch profiles or pass --await-rate-limit.";
        return false;
    }

    #endregion
}
