using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using GeminiWorker.Tools.WebSearch.Abstractions;
using GeminiWorker.Tools.WebSearch.Models;

namespace GeminiWorker.Tools.WebSearch.Providers;

/// <summary>
/// Queries web search and page scraping via the Firecrawl API.
/// </summary>
public sealed class FirecrawlSearchProvider : IWebSearchProvider
{
    #region Constants

    private const string SearchUrl = "https://api.firecrawl.dev/v2/search";
    private const string ScrapeUrl = "https://api.firecrawl.dev/v2/scrape";

    #endregion

    #region Fields

    private readonly HttpClient _httpClient;
    private readonly string? _apiKey;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of <see cref="FirecrawlSearchProvider"/>.
    /// </summary>
    /// <param name="httpClient">HTTP client for outbound requests.</param>
    /// <param name="apiKey">Optional FIRECRAWL_API_KEY override.</param>
    public FirecrawlSearchProvider(
        HttpClient httpClient,
        string? apiKey = null
    )
    {
        _httpClient = httpClient;
        _apiKey = apiKey ??
            Environment.GetEnvironmentVariable("FIRECRAWL_API_KEY");
    }

    #endregion

    #region Properties

    /// <inheritdoc />
    public string Name => "firecrawl";

    /// <inheritdoc />
    public bool IsConfigured => !string.IsNullOrWhiteSpace(_apiKey);

    #endregion

    #region Public Methods

    /// <inheritdoc />
    public async Task<WebSearchResponse> SearchAsync(
        WebSearchRequest request,
        CancellationToken ct = default
    )
    {
        EnsureConfigured();

        Dictionary<string, object> payload = new()
        {
            ["query"] = request.Query,
            ["limit"] = request.MaxResults
        };
        string json = await PostJsonAsync(SearchUrl, payload, ct);
        List<WebSearchItem> items = ParseSearchItems(json, request.MaxResults);
        WebSearchResponse result = new(
            Provider: Name,
            Summary: null,
            Items: items
        );
        return result;
    }

    /// <summary>
    /// Scrapes a single URL into Markdown via Firecrawl.
    /// </summary>
    /// <param name="url">Target page URL to scrape.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Extracted Markdown or plain text content.</returns>
    public async Task<string> ScrapeMarkdownAsync(
        string url,
        CancellationToken ct = default
    )
    {
        EnsureConfigured();

        Dictionary<string, object> payload = new()
        {
            ["url"] = url,
            ["formats"] = new[] { "markdown" }
        };
        string json = await PostJsonAsync(ScrapeUrl, payload, ct);
        using JsonDocument doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("data", out JsonElement data))
        {
            return string.Empty;
        }

        if (data.TryGetProperty("markdown", out JsonElement markdown))
        {
            return markdown.GetString() ?? string.Empty;
        }

        return string.Empty;
    }

    #endregion

    #region Private Helpers

    private void EnsureConfigured()
    {
        if (!IsConfigured)
        {
            throw new InvalidOperationException(
                "FIRECRAWL_API_KEY environment variable is not set."
            );
        }
    }

    private async Task<string> PostJsonAsync(
        string endpoint,
        Dictionary<string, object> payload,
        CancellationToken ct
    )
    {
        using HttpRequestMessage httpRequest = new(HttpMethod.Post, endpoint);
        httpRequest.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", _apiKey);
        httpRequest.Content = JsonContent.Create(payload);

        using HttpResponseMessage response = await _httpClient.SendAsync(
            httpRequest,
            ct
        );
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(ct);
    }

    private static List<WebSearchItem> ParseSearchItems(
        string json,
        int maxResults
    )
    {
        List<WebSearchItem> items = new();
        using JsonDocument doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("data", out JsonElement data))
        {
            return items;
        }

        JsonElement array = data;
        if (data.ValueKind == JsonValueKind.Object &&
            data.TryGetProperty("web", out JsonElement webArray))
        {
            array = webArray;
        }

        if (array.ValueKind != JsonValueKind.Array)
        {
            return items;
        }

        foreach (JsonElement entry in array.EnumerateArray())
        {
            string title = ReadProp(entry, "title");
            string url = ReadProp(entry, "url");
            string desc = ReadProp(entry, "description");
            items.Add(new WebSearchItem(title, url, desc));
            if (items.Count >= maxResults) break;
        }

        return items;
    }

    private static string ReadProp(JsonElement entry, string name)
    {
        return entry.TryGetProperty(name, out JsonElement value)
            ? value.GetString() ?? string.Empty
            : string.Empty;
    }

    #endregion
}
