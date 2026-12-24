using System.Net;
using System.Text;
using GeminiWorker.Tools.WebSearch.Models;
using GeminiWorker.Tools.WebSearch.Providers;

namespace GeminiWorker.Tests;

/// <summary>
/// Unit tests for Serper, Firecrawl, and programmatic HTML crawling.
/// </summary>
public sealed class WebSearchAndCrawlerTests
{
    #region Helper Types

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, string> _responder;

        public StubHttpMessageHandler(
            Func<HttpRequestMessage, string> responder
        )
        {
            _responder = responder;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            string body = _responder(request);
            HttpResponseMessage response = new(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    body,
                    Encoding.UTF8,
                    "application/json"
                )
            };
            return Task.FromResult(response);
        }
    }

    #endregion

    #region Tests

    /// <summary>
    /// Verifies Serper JSON results are parsed into WebSearchItem entries.
    /// </summary>
    [Fact]
    public async Task SerperSearchProvider_ParsesOrganicResults()
    {
        string json = """
            {
              "organic": [
                {
                  "title": "DotNet Docs",
                  "link": "https://learn.microsoft.com/dotnet",
                  "snippet": "Official documentation."
                }
              ]
            }
            """;
        using HttpClient client = new(new StubHttpMessageHandler(_ => json));
        SerperSearchProvider provider = new(client, apiKey: "test-key");

        WebSearchResponse response = await provider.SearchAsync(
            new WebSearchRequest("dotnet", 3)
        );

        Assert.Equal("serper", response.Provider);
        Assert.Single(response.Items);
        Assert.Equal("DotNet Docs", response.Items[0].Title);
    }

    /// <summary>
    /// Verifies Firecrawl scrape extracts Markdown content.
    /// </summary>
    [Fact]
    public async Task FirecrawlSearchProvider_ScrapesMarkdown()
    {
        string json = """
            {
              "data": {
                "markdown": "# Hello Firecrawl"
              }
            }
            """;
        using HttpClient client = new(new StubHttpMessageHandler(_ => json));
        FirecrawlSearchProvider provider = new(client, apiKey: "test-key");

        string markdown = await provider.ScrapeMarkdownAsync(
            "https://example.com"
        );

        Assert.Equal("# Hello Firecrawl", markdown);
    }

    /// <summary>
    /// Verifies ProgrammaticWebCrawler strips scripts and formats Markdown.
    /// </summary>
    [Fact]
    public void ProgrammaticWebCrawler_StripsNoiseAndExtractsLinks()
    {
        string html = """
            <html>
              <body>
                <script>alert('noise');</script>
                <h1>Heading One</h1>
                <p>Welcome to <a href="/docs">Docs</a>.</p>
                <ul><li>Item A</li></ul>
              </body>
            </html>
            """;
        Uri pageUri = new("https://example.com/start");

        (string markdown, List<Uri> links) = ProgrammaticWebCrawler.ExtractPage(
            pageUri,
            html
        );

        Assert.DoesNotContain("alert", markdown);
        Assert.Contains("# Heading One", markdown);
        Assert.Contains("[Docs](/docs)", markdown);
        Assert.Contains("- Item A", markdown);
        Assert.Single(links);
        Assert.Equal("https://example.com/docs", links[0].ToString());
    }

    #endregion
}
