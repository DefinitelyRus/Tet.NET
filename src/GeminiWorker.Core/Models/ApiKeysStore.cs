namespace GeminiWorker.Core.Models;

/// <summary>
/// Root container for multiple API key entries loaded from JSON.
/// </summary>
public sealed class ApiKeysStore
{
    #region Properties

    /// <summary>
    /// Collection of configured API key entries across platforms.
    /// </summary>
    public List<ApiKeyEntry> Entries { get; set; } = new();

    #endregion
}
