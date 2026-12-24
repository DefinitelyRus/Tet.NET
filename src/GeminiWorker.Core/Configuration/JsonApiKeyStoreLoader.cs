using System.Text.Json;
using GeminiWorker.Core.Abstractions;
using GeminiWorker.Core.Logging;
using GeminiWorker.Core.Models;

namespace GeminiWorker.Core.Configuration;

/// <summary>
/// Loads <see cref="ApiKeysStore"/> from config/api-keys.json with fallback
/// to standard environment variables.
/// </summary>
public sealed class JsonApiKeyStoreLoader : IApiKeyStoreLoader
{
    #region Constants

    private const string DefaultRelativePath = "config/api-keys.json";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    #endregion

    #region Public Methods

    /// <inheritdoc />
    public ApiKeysStore Load(string? explicitPath = null)
    {
        string? resolvedPath = ResolvePath(explicitPath);
        if (resolvedPath is null)
        {
            ApiKeysStore empty = new();
            return empty;
        }

        try
        {
            string json = File.ReadAllText(resolvedPath);
            ApiKeysStore? store = JsonSerializer.Deserialize<ApiKeysStore>(
                json,
                SerializerOptions
            );
            return store ?? new ApiKeysStore();
        }

        catch (Exception ex)
        {
            string message =
                $"Failed to load API keys '{resolvedPath}': {ex.Message}";
            Log.Warn(message);
            ApiKeysStore empty = new();
            return empty;
        }
    }

    /// <inheritdoc />
    public string? ResolveKey(
        string platform,
        string? entryId = null,
        string? explicitPath = null
    )
    {
        ApiKeysStore store = Load(explicitPath);

        if (!string.IsNullOrWhiteSpace(entryId))
        {
            ApiKeyEntry? byId = store.Entries.FirstOrDefault(
                entry => IsPlatformMatch(entry, platform) &&
                    IsIdOrNameMatch(entry, entryId) &&
                    !string.IsNullOrWhiteSpace(entry.ApiKey)
            );
            if (byId is not null) return byId.ApiKey;
        }

        ApiKeyEntry? defaultEntry = store.Entries.FirstOrDefault(
            entry => IsPlatformMatch(entry, platform) &&
                entry.IsDefault &&
                !string.IsNullOrWhiteSpace(entry.ApiKey)
        );
        if (defaultEntry is not null) return defaultEntry.ApiKey;

        ApiKeyEntry? firstEntry = store.Entries.FirstOrDefault(
            entry => IsPlatformMatch(entry, platform) &&
                !string.IsNullOrWhiteSpace(entry.ApiKey)
        );
        if (firstEntry is not null) return firstEntry.ApiKey;

        return ResolveEnvironmentFallback(platform);
    }

    #endregion

    #region Private Helpers

    private static bool IsPlatformMatch(ApiKeyEntry entry, string platform)
    {
        return string.Equals(
            entry.Platform,
            platform,
            StringComparison.OrdinalIgnoreCase
        );
    }

    private static bool IsIdOrNameMatch(ApiKeyEntry entry, string identifier)
    {
        return string.Equals(
            entry.Id,
            identifier,
            StringComparison.OrdinalIgnoreCase
        ) || string.Equals(
            entry.Name,
            identifier,
            StringComparison.OrdinalIgnoreCase
        );
    }

    private static string? ResolveEnvironmentFallback(string platform)
    {
        string normalized = platform.ToLowerInvariant();
        if (normalized == "gemini")
        {
            string? geminiKey = Environment.GetEnvironmentVariable(
                "GEMINI_API_KEY"
            );
            if (!string.IsNullOrWhiteSpace(geminiKey)) return geminiKey;

            string? googleKey = Environment.GetEnvironmentVariable(
                "GOOGLE_API_KEY"
            );
            return string.IsNullOrWhiteSpace(googleKey) ? null : googleKey;
        }

        if (normalized == "serper")
        {
            string? serper = Environment.GetEnvironmentVariable(
                "SERPER_API_KEY"
            );
            return string.IsNullOrWhiteSpace(serper) ? null : serper;
        }

        if (normalized == "firecrawl")
        {
            string? firecrawl = Environment.GetEnvironmentVariable(
                "FIRECRAWL_API_KEY"
            );
            return string.IsNullOrWhiteSpace(firecrawl) ? null : firecrawl;
        }

        return null;
    }

    private static string? ResolvePath(string? explicitPath)
    {
        if (!string.IsNullOrWhiteSpace(explicitPath))
        {
            return File.Exists(explicitPath) ? explicitPath : null;
        }

        string cwdCandidate = Path.Combine(
            Directory.GetCurrentDirectory(),
            DefaultRelativePath
        );
        if (File.Exists(cwdCandidate)) return cwdCandidate;

        string baseCandidate = Path.Combine(
            AppContext.BaseDirectory,
            DefaultRelativePath
        );
        return File.Exists(baseCandidate) ? baseCandidate : null;
    }

    #endregion
}
