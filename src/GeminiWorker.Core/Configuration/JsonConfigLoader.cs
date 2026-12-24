using System.Text.Json;
using GeminiWorker.Core.Abstractions;
using GeminiWorker.Core.Logging;
using GeminiWorker.Core.Models;

namespace GeminiWorker.Core.Configuration;

/// <summary>
/// Loads <see cref="WorkerConfig"/> from a JSON file on disk.
/// </summary>
public sealed class JsonConfigLoader : IConfigLoader
{
    #region Constants

    private const string DefaultRelativePath = "config/worker-config.json";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    #endregion

    #region Public Methods

    /// <inheritdoc />
    public WorkerConfig Load(string? explicitPath = null)
    {
        string? resolvedPath = ResolvePath(explicitPath);
        if (resolvedPath is null)
        {
            WorkerConfig fallback = new();
            return fallback;
        }

        try
        {
            string json = File.ReadAllText(resolvedPath);
            WorkerConfig? config = JsonSerializer.Deserialize<WorkerConfig>(
                json,
                SerializerOptions
            );
            return config ?? new WorkerConfig();
        }

        catch (Exception ex)
        {
            string message =
                $"Failed to load config '{resolvedPath}': {ex.Message}";
            Log.Warn(message);
            WorkerConfig fallback = new();
            return fallback;
        }
    }

    #endregion

    #region Private Helpers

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
