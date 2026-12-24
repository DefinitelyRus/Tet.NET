using GeminiWorker.Tools.WebSearch.Models;

namespace GeminiWorker.Tools.WebSearch.Abstractions;

/// <summary>
/// Defines a pluggable web search backend provider.
/// </summary>
public interface IWebSearchProvider
{
    #region Properties

    /// <summary>
    /// Provider identifier such as serper, firecrawl, or grounding.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// True when the required API key or configuration is available.
    /// </summary>
    bool IsConfigured { get; }

    #endregion

    #region Methods

    /// <summary>
    /// Executes a web search query against the provider.
    /// </summary>
    /// <param name="request">Search query parameters.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Normalized search response.</returns>
    Task<WebSearchResponse> SearchAsync(
        WebSearchRequest request,
        CancellationToken ct = default
    );

    #endregion
}
