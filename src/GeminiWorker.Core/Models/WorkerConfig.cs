namespace GeminiWorker.Core.Models;

/// <summary>
/// Root configuration settings for the worker agent and tools.
/// </summary>
public sealed class WorkerConfig
{
    #region Properties

    /// <summary>
    /// Default Gemini model identifier used when none is specified.
    /// </summary>
    public string DefaultModel { get; set; } = "gemini-2.5-flash";

    /// <summary>
    /// Default personality preset name loaded from personalities/.
    /// </summary>
    public string DefaultPersonality { get; set; } = "concise";

    /// <summary>
    /// Maximum tool-calling iterations per agent run.
    /// </summary>
    public int MaxIterations { get; set; } = 15;

    /// <summary>
    /// Default timeout in seconds for external commands and scripts.
    /// </summary>
    public int DefaultTimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// Optional explicit path to the AutoHotkey v2 executable.
    /// </summary>
    public string? AutoHotkeyPath { get; set; }

    /// <summary>
    /// Optional explicit path to api-keys.json.
    /// </summary>
    public string? ApiKeysPath { get; set; }

    /// <summary>
    /// List of known Gemini model names displayed by --list-models.
    /// </summary>
    public List<string> KnownModels { get; set; } =
    [
        "gemini-2.5-flash",
        "gemini-2.5-flash-lite",
        "gemini-2.5-pro"
    ];

    /// <summary>
    /// Regex or substring patterns automatically allowed in Standard mode.
    /// </summary>
    public List<string> AllowedPatterns { get; set; } = new();

    /// <summary>
    /// Regex or substring patterns denied unless Unrestricted is active.
    /// </summary>
    public List<string> BlockedPatterns { get; set; } = new();

    #endregion
}
