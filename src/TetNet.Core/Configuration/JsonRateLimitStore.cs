using System.Collections.Concurrent;
using System.Text.Json;
using TetNet.Core.Abstractions;
using TetNet.Core.Logging;
using TetNet.Core.Models;

namespace TetNet.Core.Configuration;

/// <summary>
/// Thread-safe, service-wide rate-limit store backed by an in-memory map
/// and an optional writable JSON file. Falls back to in-memory only when
/// no writable path is available.
/// </summary>
public sealed class JsonRateLimitStore : IRateLimitStore
{
    #region Fields

    private readonly ConcurrentDictionary<string, KeyRateLimitState> _limits =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly string? _filePath;
    private readonly object _fileLock = new();

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true
    };

    #endregion

    #region Constructors

    /// <summary>
    /// Creates a rate-limit store using <paramref name="explicitPath"/> or
    /// <c>TETNET_RATE_LIMITS_PATH</c> if writable; otherwise runs in-memory.
    /// </summary>
    public JsonRateLimitStore(string? explicitPath = null)
    {
        _filePath = ResolveWritablePath(explicitPath);
        if (_filePath is not null)
        {
            LoadFromDisk();
        }
    }

    #endregion

    #region Public Methods

    /// <inheritdoc />
    public KeyRateLimitState? GetActiveLimit(string platform, string keyId)
    {
        string composite = BuildKey(platform, keyId);
        if (!_limits.TryGetValue(composite, out KeyRateLimitState? state))
        {
            return null;
        }

        if (state.LimitedUntilUtc <= DateTimeOffset.UtcNow)
        {
            _limits.TryRemove(composite, out _);
            SaveToDisk();
            return null;
        }

        return state;
    }

    /// <inheritdoc />
    public void MarkLimited(
        string platform,
        string keyId,
        RateLimitKind kind,
        DateTimeOffset limitedUntilUtc,
        string? error = null
    )
    {
        string composite = BuildKey(platform, keyId);
        KeyRateLimitState state = new()
        {
            Platform = platform,
            KeyId = keyId,
            LimitKind = kind,
            LimitedUntilUtc = limitedUntilUtc,
            LastError = error
        };

        _limits[composite] = state;
        SaveToDisk();
    }

    /// <inheritdoc />
    public void ClearLimit(string platform, string keyId)
    {
        string composite = BuildKey(platform, keyId);
        if (_limits.TryRemove(composite, out _))
        {
            SaveToDisk();
        }
    }

    #endregion

    #region Private Helpers

    private static string BuildKey(string platform, string keyId)
    {
        string p = platform.Trim().ToLowerInvariant();
        string k = keyId.Trim().ToLowerInvariant();
        return $"{p}:{k}";
    }

    private static string? ResolveWritablePath(string? explicitPath)
    {
        string? candidate = explicitPath;
        if (string.IsNullOrWhiteSpace(candidate))
        {
            candidate = Environment.GetEnvironmentVariable(
                "TETNET_RATE_LIMITS_PATH"
            );
        }

        if (string.IsNullOrWhiteSpace(candidate))
        {
            candidate = Path.Combine(
                Directory.GetCurrentDirectory(),
                "data",
                "rate-limits.json"
            );
        }

        try
        {
            string? dir = Path.GetDirectoryName(candidate);
            if (!string.IsNullOrWhiteSpace(dir))
            {
                Directory.CreateDirectory(dir);
            }

            using FileStream stream = File.Open(
                candidate,
                FileMode.OpenOrCreate,
                FileAccess.ReadWrite,
                FileShare.Read
            );
            return candidate;
        }

        catch
        {
            return null;
        }
    }

    private void LoadFromDisk()
    {
        if (_filePath is null || !File.Exists(_filePath)) return;

        try
        {
            string json = File.ReadAllText(_filePath);
            if (string.IsNullOrWhiteSpace(json)) return;

            List<KeyRateLimitState>? items =
                JsonSerializer.Deserialize<List<KeyRateLimitState>>(
                    json,
                    SerializerOptions
                );
            if (items is null) return;

            DateTimeOffset now = DateTimeOffset.UtcNow;
            foreach (KeyRateLimitState item in items)
            {
                if (item.LimitedUntilUtc > now)
                {
                    _limits[BuildKey(item.Platform, item.KeyId)] = item;
                }
            }
        }

        catch (Exception ex)
        {
            Log.Warn($"Failed to load rate limits '{_filePath}': {ex.Message}");
        }
    }

    private void SaveToDisk()
    {
        if (_filePath is null) return;

        lock (_fileLock)
        {
            try
            {
                List<KeyRateLimitState> active = _limits.Values
                    .Where(s => s.LimitedUntilUtc > DateTimeOffset.UtcNow)
                    .ToList();
                string json = JsonSerializer.Serialize(
                    active,
                    SerializerOptions
                );
                File.WriteAllText(_filePath, json);
            }

            catch (Exception ex)
            {
                Log.Warn($"Failed to save rate limits '{_filePath}': {ex.Message}");
            }
        }
    }

    #endregion
}
