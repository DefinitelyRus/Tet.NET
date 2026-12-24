namespace GeminiWorker.Tools.WebSearch.Models;

/// <summary>
/// Parameters for executing a web search query.
/// </summary>
/// <param name="Query">Search query text.</param>
/// <param name="MaxResults">Maximum number of results to return.</param>
public sealed record WebSearchRequest(
    string Query,
    int MaxResults = 5
);
