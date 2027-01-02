using System.Text;
using Swarm.Core.Abstractions;
using Swarm.Core.Logging;
using Swarm.Core.Models;

namespace Swarm.Core.Configuration;

/// <summary>
/// Loads <see cref="ApiKeysStore"/> from a .env file with fallback to process
/// environment variables.
/// </summary>
public sealed class EnvApiKeyStoreLoader : IApiKeyStoreLoader
{
    #region Constants

    private const string DefaultFileName = ".env";

    private static readonly (string Prefix, string Platform)[] KeyPrefixes =
    [
        ("GEMINI_GPK", "gemini"),
        ("SERPER_SWARM", "serper"),
        ("FIRECRAWL_SWARM", "firecrawl"),
        ("GEMINI_API_KEY", "gemini"),
        ("SERPER_API_KEY", "serper"),
        ("FIRECRAWL_API_KEY", "firecrawl")
    ];

    #endregion

    #region Public Methods

    /// <inheritdoc />
    public ApiKeysStore Load(string? explicitPath = null)
    {
        ApiKeysStore store = new();
        string? resolvedPath = ResolvePath(explicitPath);
        if (resolvedPath is null) return store;

        try
        {
            string[] lines = File.ReadAllLines(resolvedPath);
            foreach (string rawLine in lines)
            {
                if (!TryParseEnvLine(rawLine, out string key, out string value))
                {
                    continue;
                }

                if (TryMapToEntry(key, value, out ApiKeyEntry? entry) &&
                    entry is not null)
                {
                    store.Entries.Add(entry);
                }
            }
        }

        catch (Exception ex)
        {
            Log.Warn($"Failed to load .env '{resolvedPath}': {ex.Message}");
        }

        return store;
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

            string? envById = ResolveNamedEnvironmentFallback(
                platform,
                entryId
            );
            if (!string.IsNullOrWhiteSpace(envById)) return envById;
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

    private static string? ResolvePath(string? explicitPath)
    {
        if (!string.IsNullOrWhiteSpace(explicitPath) &&
            File.Exists(explicitPath))
        {
            return explicitPath;
        }

        string cwdPath = Path.Combine(
            Directory.GetCurrentDirectory(),
            DefaultFileName
        );
        if (File.Exists(cwdPath)) return cwdPath;

        string basePath = Path.Combine(
            AppContext.BaseDirectory,
            DefaultFileName
        );
        if (File.Exists(basePath)) return basePath;

        DirectoryInfo? dir = Directory.GetParent(AppContext.BaseDirectory.TrimEnd(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar
        ));
        while (dir is not null)
        {
            string candidate = Path.Combine(dir.FullName, DefaultFileName);
            if (File.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }

        return null;
    }

    private static bool TryParseEnvLine(
        string rawLine,
        out string key,
        out string value
    )
    {
        key = string.Empty;
        value = string.Empty;

        string trimmed = rawLine.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith('#'))
        {
            return false;
        }

        if (trimmed.StartsWith("export ", StringComparison.Ordinal))
        {
            trimmed = trimmed["export ".Length..].TrimStart();
        }

        int equalsIndex = trimmed.IndexOf('=');
        if (equalsIndex <= 0) return false;

        key = trimmed[..equalsIndex].Trim();
        string rawValue = trimmed[(equalsIndex + 1)..].Trim();
        value = UnquoteValue(rawValue);
        return !string.IsNullOrEmpty(key);
    }

    private static string UnquoteValue(string rawValue)
    {
        if (rawValue.Length >= 2 &&
            rawValue.StartsWith('\'') &&
            rawValue.EndsWith('\''))
        {
            return rawValue[1..^1];
        }

        if (rawValue.Length >= 2 &&
            rawValue.StartsWith('"') &&
            rawValue.EndsWith('"'))
        {
            string inner = rawValue[1..^1];
            StringBuilder sb = new(inner.Length);
            for (int i = 0; i < inner.Length; i++)
            {
                if (inner[i] == '\\' && i + 1 < inner.Length)
                {
                    char next = inner[i + 1];
                    if (next == 'n')
                    {
                        sb.Append('\n');
                        i++;
                        continue;
                    }

                    if (next == '"' || next == '\\')
                    {
                        sb.Append(next);
                        i++;
                        continue;
                    }
                }

                sb.Append(inner[i]);
            }

            return sb.ToString();
        }

        return rawValue;
    }

    private static bool TryMapToEntry(
        string key,
        string value,
        out ApiKeyEntry? entry
    )
    {
        entry = null;
        if (string.IsNullOrWhiteSpace(value)) return false;

        if (string.Equals(
                key,
                "GOOGLE_API_KEY",
                StringComparison.OrdinalIgnoreCase
            ))
        {
            entry = new ApiKeyEntry
            {
                Id = "google",
                Name = "GOOGLE_API_KEY",
                Platform = "gemini",
                ApiKey = value,
                IsDefault = false
            };
            return true;
        }

        foreach ((string prefix, string platform) in KeyPrefixes)
        {
            if (string.Equals(key, prefix, StringComparison.OrdinalIgnoreCase))
            {
                entry = new ApiKeyEntry
                {
                    Id = "default",
                    Name = key,
                    Platform = platform,
                    ApiKey = value,
                    IsDefault = true
                };
                return true;
            }

            string namedPrefix = prefix + "_";
            if (key.StartsWith(namedPrefix, StringComparison.OrdinalIgnoreCase))
            {
                string entryId = key[namedPrefix.Length..].ToLowerInvariant();
                if (string.IsNullOrWhiteSpace(entryId)) return false;

                entry = new ApiKeyEntry
                {
                    Id = entryId,
                    Name = key,
                    Platform = platform,
                    ApiKey = value,
                    IsDefault = false
                };
                return true;
            }
        }

        return false;
    }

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

    private static string? ResolveNamedEnvironmentFallback(
        string platform,
        string entryId
    )
    {
        string upperId = entryId.Trim().ToUpperInvariant();
        string normalized = platform.ToLowerInvariant();

        string[] candidates = normalized switch
        {
            "gemini" => [$"GEMINI_GPK_{upperId}", $"GEMINI_API_KEY_{upperId}"],
            "serper" => [
                $"SERPER_SWARM_{upperId}",
                $"SERPER_API_KEY_{upperId}"
            ],
            "firecrawl" => [
                $"FIRECRAWL_SWARM_{upperId}",
                $"FIRECRAWL_API_KEY_{upperId}"
            ],
            _ => [$"{platform.ToUpperInvariant()}_API_KEY_{upperId}"]
        };

        foreach (string envVar in candidates)
        {
            string? val = Environment.GetEnvironmentVariable(envVar);
            if (!string.IsNullOrWhiteSpace(val)) return val;
        }

        return null;
    }

    private static string? ResolveEnvironmentFallback(string platform)
    {
        string normalized = platform.ToLowerInvariant();
        string[] candidates = normalized switch
        {
            "gemini" => ["GEMINI_GPK", "GEMINI_API_KEY", "GOOGLE_API_KEY"],
            "serper" => ["SERPER_SWARM", "SERPER_API_KEY"],
            "firecrawl" => [
                "FIRECRAWL_SWARM",
                "FIRECRAWL_API_KEY"
            ],
            _ => [$"{platform.ToUpperInvariant()}_API_KEY"]
        };

        foreach (string envVar in candidates)
        {
            string? val = Environment.GetEnvironmentVariable(envVar);
            if (!string.IsNullOrWhiteSpace(val)) return val;
        }

        return null;
    }

    #endregion
}
