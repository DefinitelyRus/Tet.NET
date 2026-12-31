using System.Text.Json;
using TetNet.Core.Logging;
using TetNet.Core.Models;

namespace TetNet.Core.Configuration;

/// <summary>
/// Loads <see cref="AgentProfile"/> definitions from JSON files.
/// </summary>
public sealed class AgentProfileLoader
{
    #region Constants

    private const string DefaultProfilesDir = "config/profiles";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    #endregion

    #region Public Methods

    /// <summary>
    /// Loads all profiles from <paramref name="profilesDirectory"/> or the
    /// default config/profiles directory.
    /// </summary>
    public IReadOnlyDictionary<string, AgentProfile> LoadAll(
        string? profilesDirectory = null
    )
    {
        Dictionary<string, AgentProfile> profiles = new(
            StringComparer.OrdinalIgnoreCase
        );

        string? dir = ResolveDirectory(profilesDirectory);
        if (dir is null) return profiles;

        foreach (string file in Directory.GetFiles(dir, "*.json"))
        {
            try
            {
                string json = File.ReadAllText(file);
                AgentProfile? profile =
                    JsonSerializer.Deserialize<AgentProfile>(
                        json,
                        SerializerOptions
                    );
                if (profile is null || string.IsNullOrWhiteSpace(profile.Name))
                {
                    continue;
                }

                profiles[profile.Name] = profile;
            }

            catch (Exception ex)
            {
                Log.Warn($"Failed to load profile '{file}': {ex.Message}");
            }
        }

        return profiles;
    }

    #endregion

    #region Private Helpers

    private static string? ResolveDirectory(string? explicitDir)
    {
        if (!string.IsNullOrWhiteSpace(explicitDir) &&
            Directory.Exists(explicitDir))
        {
            return explicitDir;
        }

        string cwdDir = Path.Combine(
            Directory.GetCurrentDirectory(),
            DefaultProfilesDir
        );
        if (Directory.Exists(cwdDir)) return cwdDir;

        string baseDir = Path.Combine(
            AppContext.BaseDirectory,
            DefaultProfilesDir
        );
        if (Directory.Exists(baseDir)) return baseDir;

        return null;
    }

    #endregion
}
