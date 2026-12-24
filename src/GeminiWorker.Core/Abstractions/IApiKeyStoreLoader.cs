using GeminiWorker.Core.Models;

namespace GeminiWorker.Core.Abstractions;

/// <summary>
/// Loads and resolves API keys from JSON storage with env fallback.
/// </summary>
public interface IApiKeyStoreLoader
{
    #region Methods

    /// <summary>
    /// Loads all stored API key entries from disk.
    /// </summary>
    /// <param name="explicitPath">Optional path to api-keys.json.</param>
    /// <returns>Loaded <see cref="ApiKeysStore"/> or an empty store.</returns>
    ApiKeysStore Load(string? explicitPath = null);

    /// <summary>
    /// Resolves an API key for <paramref name="platform"/> by optional ID,
    /// platform default, first matching entry, or environment variable.
    /// </summary>
    /// <param name="platform">Platform identifier (e.g. gemini).</param>
    /// <param name="entryId">Optional explicit entry ID or name.</param>
    /// <param name="explicitPath">Optional path to api-keys.json.</param>
    /// <returns>Resolved API key string, or null if unavailable.</returns>
    string? ResolveKey(
        string platform,
        string? entryId = null,
        string? explicitPath = null
    );

    #endregion
}
