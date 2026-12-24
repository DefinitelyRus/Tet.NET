namespace GeminiWorker.Tools.WebSearch.Models;

/// <summary>
/// Response returned by a web search provider.
/// </summary>
/// <param name="Provider">Name of the provider that executed.</param>
/// <param name="Summary">Optional synthesized summary text.</param>
/// <param name="Items">Structured result items returned.</param>
public sealed record WebSearchResponse(
    string Provider,
    string? Summary,
    IReadOnlyList<WebSearchItem> Items
);
