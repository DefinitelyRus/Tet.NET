namespace GeminiWorker.Core.Models;

/// <summary>
/// Represents a single stored API key entry for a supported platform.
/// </summary>
public sealed class ApiKeyEntry
{
    #region Properties

    /// <summary>
    /// Unique identifier for selecting this API key entry.
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Human-readable display name for this entry.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Target platform name such as gemini, serper, or firecrawl.
    /// </summary>
    public string Platform { get; set; } = string.Empty;

    /// <summary>
    /// Short purpose description (up to 120 characters).
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Secret API key string.
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>
    /// True when this entry is the preferred default for its platform.
    /// </summary>
    public bool IsDefault { get; set; }

    #endregion
}
