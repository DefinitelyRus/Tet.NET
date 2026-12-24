using GeminiWorker.Tools.Hid.Abstractions;

namespace GeminiWorker.Tools.Hid;

/// <summary>
/// Default AutoHotkey v2 locator checking config, PATH, and standard paths.
/// </summary>
public sealed class AhkLocator : IAhkLocator
{
    #region Constants

    private const string DefaultInstallPath =
        @"C:\Program Files\AutoHotkey\v2\AutoHotkey64.exe";

    #endregion

    #region Fields

    private readonly string? _configuredPath;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of <see cref="AhkLocator"/>.
    /// </summary>
    /// <param name="configuredPath">Optional explicit executable path.</param>
    public AhkLocator(string? configuredPath = null)
    {
        _configuredPath = configuredPath;
    }

    #endregion

    #region Public Methods

    /// <inheritdoc />
    public string? Locate()
    {
        if (!string.IsNullOrWhiteSpace(_configuredPath) &&
            File.Exists(_configuredPath))
        {
            return _configuredPath;
        }

        string? fromPath = FindInPath("AutoHotkey64.exe")
            ?? FindInPath("AutoHotkey.exe");
        if (fromPath is not null) return fromPath;

        return File.Exists(DefaultInstallPath) ? DefaultInstallPath : null;
    }

    #endregion

    #region Private Helpers

    private static string? FindInPath(string executableName)
    {
        string? envPath = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(envPath)) return null;

        string[] dirs = envPath.Split(
            Path.PathSeparator,
            StringSplitOptions.RemoveEmptyEntries
        );
        foreach (string dir in dirs)
        {
            string candidate = Path.Combine(dir.Trim(), executableName);
            if (File.Exists(candidate)) return candidate;
        }

        return null;
    }

    #endregion
}
