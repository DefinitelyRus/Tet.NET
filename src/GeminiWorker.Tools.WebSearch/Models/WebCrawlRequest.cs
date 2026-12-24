namespace GeminiWorker.Tools.WebSearch.Models;

/// <summary>
/// Parameters for crawling or scraping one or more web pages.
/// </summary>
/// <param name="Url">Starting URL to crawl or scrape.</param>
/// <param name="MaxPages">Maximum pages to visit (same-host BFS).</param>
/// <param name="Engine">Engine name: programmatic or firecrawl.</param>
public sealed record WebCrawlRequest(
    string Url,
    int MaxPages = 1,
    string Engine = "programmatic"
);
