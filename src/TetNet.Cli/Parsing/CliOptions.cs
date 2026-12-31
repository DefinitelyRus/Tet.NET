using TetNet.Core.Models;

namespace TetNet.Cli.Parsing;

/// <summary>
/// Parsed command-line options for the worker CLI executable.
/// </summary>
public sealed class CliOptions
{
    #region Properties

    /// <summary>
    /// Positional prompt text provided on the command line.
    /// </summary>
    public string? Prompt { get; set; }

    /// <summary>
    /// Optional Gemini model identifier override.
    /// </summary>
    public string? Model { get; set; }

    /// <summary>
    /// Optional personality preset name override.
    /// </summary>
    public string? Personality { get; set; }

    /// <summary>
    /// Optional explicit path to worker-config.json.
    /// </summary>
    public string? ConfigPath { get; set; }

    /// <summary>
    /// Optional explicit path to .env file.
    /// </summary>
    public string? ApiKeysPath { get; set; }

    /// <summary>
    /// Optional agent profile name (e.g. budgie, parrot, maya).
    /// </summary>
    public string? Profile { get; set; }

    /// <summary>
    /// Whether to wait for day-long rate limits to lift.
    /// </summary>
    public bool AwaitRateLimit { get; set; }

    /// <summary>
    /// Optional API key entry ID override.
    /// </summary>
    public string? ApiKeyId { get; set; }

    /// <summary>
    /// Optional default working directory for tool operations.
    /// </summary>
    public string? WorkingDirectory { get; set; }

    /// <summary>
    /// True to emit structured JSON output in single-shot mode.
    /// </summary>
    public bool JsonOutput { get; set; }

    /// <summary>
    /// True to launch the interactive REPL mode.
    /// </summary>
    public bool ReplMode { get; set; }

    /// <summary>
    /// True to run as a stdio JSON-RPC MCP server.
    /// </summary>
    public bool McpMode { get; set; }

    /// <summary>
    /// Optional path to a batch task file (JSON array or text prompts).
    /// </summary>
    public string? BatchPath { get; set; }

    /// <summary>
    /// Maximum number of concurrent tasks in batch mode.
    /// </summary>
    public int MaxConcurrency { get; set; } = 4;

    /// <summary>
    /// Optional per-task timeout in seconds in batch mode.
    /// </summary>
    public int? TimeoutSeconds { get; set; }

    /// <summary>
    /// Active safety mode controlling tool checks.
    /// </summary>
    public SafetyMode SafetyMode { get; set; } = SafetyMode.Standard;

    /// <summary>
    /// True to print registered tools and exit.
    /// </summary>
    public bool ListTools { get; set; }

    /// <summary>
    /// True to print available personality presets and exit.
    /// </summary>
    public bool ListPersonalities { get; set; }

    /// <summary>
    /// True to print configured Gemini model names and exit.
    /// </summary>
    public bool ListModels { get; set; }

    /// <summary>
    /// True to print configured API key entries and exit.
    /// </summary>
    public bool ListKeys { get; set; }

    /// <summary>
    /// True to display CLI usage help and exit.
    /// </summary>
    public bool ShowHelp { get; set; }

    /// <summary>
    /// Optional parsing error message when arguments are invalid.
    /// </summary>
    public string? ErrorMessage { get; set; }

    #endregion
}
