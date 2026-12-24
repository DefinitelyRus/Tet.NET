using System.Net.Http.Json;
using System.Text.Json;
using GeminiWorker.Tools.WebSearch.Abstractions;
using GeminiWorker.Tools.WebSearch.Models;

namespace GeminiWorker.Tools.WebSearch.Providers;

/// <summary>
/// Queries Google search results via the Serper API.
/// </summary>
public sealed class SerperSearchProvider : IWebSearchProvider
{
    #region Constants

    private const string EndpointUrl = "https://google.serper.dev/search";

    #endregion

    #region Fields

    private readonly HttpClient _httpClient;
    private readonly string? _apiKey;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of <see cref="SerperSearchProvider"/>.
    /// </summary>
    /// <param name="httpClient">HTTP client for outbound requests.</param>
    /// <param name="apiKey">Optional explicit SERPER_API_KEY override.</param>
    public SerperSearchProvider(
        HttpClient httpClient,
        string? apiKey = null
    )
    {
        _httpClient = httpClient;
        _apiKey = apiKey
            ?? Environment.GetEnvironmentVariable("SERPER_API_KEY");
    }

    #endregion

    #region Properties

    /// <inheritdoc />
    public string Name => "serper";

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
        if (!IsConfigured)
        {
            throw new InvalidOperationException(
                "SERPER_API_KEY environment variable is not set."
            );
        }

        using HttpRequestMessage httpRequest = new(
            HttpMethod.Post,
            EndpointUrl
        );
        httpRequest.Headers.Add("X-API-KEY", _apiKey);
        Dictionary<string, object> payload = new()
        {
            ["q"] = request.Query,
            ["num"] = request.MaxResults
        };
        httpRequest.Content = JsonContent.Create(payload);

        using HttpResponseMessage response = await _httpClient.SendAsync(
            httpRequest,
            ct
        );
        response.EnsureSuccessStatusCode();

        string json = await response.Content.ReadAsStringAsync(ct);
        List<WebSearchItem> items = ParseItems(json, request.MaxResults);
        WebSearchResponse result = new(
            Provider: Name,
            Summary: null,
            Items: items
        );
        return result;
    }

    #endregion

    #region Private Helpers

    private static List<WebSearchItem> ParseItems(string json, int maxResults)
    {
        List<WebSearchItem> items = new();
        using JsonDocument doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("organic", out JsonElement array))
        {
            return items;
        }

        foreach (JsonElement entry in array.EnumerateArray())
        {
            string title = entry.TryGetProperty("title", out JsonElement t)
                ? t.GetString() ?? string.Empty
                : string.Empty;
            string url = entry.TryGetProperty("link", out JsonElement l)
                ? l.GetString() ?? string.Empty
                : string.Empty;
            string snippet = entry.TryGetProperty("snippet", out JsonElement s)
                ? s.GetString() ?? string.Empty
                : string.Empty;
            items.Add(new WebSearchItem(title, url, snippet));
            if (items.Count >= maxResults) break;
        }

        return items;
    }

    #endregion
}
