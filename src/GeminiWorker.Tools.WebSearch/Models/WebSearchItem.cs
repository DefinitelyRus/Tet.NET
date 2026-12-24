namespace GeminiWorker.Tools.WebSearch.Models;

/// <summary>
/// Represents a single web search result entry.
/// </summary>
/// <param name="Title">Page or result title.</param>
/// <param name="Url">Result URL.</param>
/// <param name="Snippet">Short summary or excerpt.</param>
public sealed record WebSearchItem(
    string Title,
    string Url,
    string Snippet
);
