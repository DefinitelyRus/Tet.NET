using GeminiWorker.Tools.WebSearch.Abstractions;
using GeminiWorker.Tools.WebSearch.Models;
using Google.GenAI;
using Google.GenAI.Types;

namespace GeminiWorker.Tools.WebSearch.Providers;

/// <summary>
/// Performs grounded web search using Google Search via the Gemini API.
/// </summary>
public sealed class GeminiGroundingSearchProvider : IWebSearchProvider
{
    #region Fields

    private readonly string _model;
    private readonly string? _explicitApiKey;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of
    /// <see cref="GeminiGroundingSearchProvider"/>.
    /// </summary>
    /// <param name="model">Gemini model supporting Google Search grounding.</param>
    /// <param name="apiKey">Optional explicit API key override.</param>
    public GeminiGroundingSearchProvider(
        string model = "gemini-2.5-flash",
        string? apiKey = null
    )
    {
        _model = model;
        _explicitApiKey = apiKey;
    }

    #endregion

    #region Properties

    /// <inheritdoc />
    public string Name => "grounding";

    /// <inheritdoc />
    public bool IsConfigured => ResolveApiKey() is not null;

    #endregion

    #region Public Methods

    /// <inheritdoc />
    public async Task<WebSearchResponse> SearchAsync(
        WebSearchRequest request,
        CancellationToken ct = default
    )
    {
        string? apiKey = ResolveApiKey();
        if (apiKey is null)
        {
            throw new InvalidOperationException(
                "Missing GEMINI_API_KEY or GOOGLE_API_KEY for grounding."
            );
        }

        Client client = new(apiKey: apiKey);
        Tool searchTool = new() { GoogleSearch = new GoogleSearch() };
        GenerateContentConfig config = new() { Tools = [searchTool] };

        GenerateContentResponse response =
            await client.Models.GenerateContentAsync(
                model: _model,
                contents: request.Query,
                config: config,
                cancellationToken: ct
            );

        List<WebSearchItem> items = ExtractChunks(response, request.MaxResults);
        WebSearchResponse result = new(
            Provider: Name,
            Summary: response.Text,
            Items: items
        );
        return result;
    }

    #endregion

    #region Private Helpers

    private string? ResolveApiKey()
    {
        if (!string.IsNullOrWhiteSpace(_explicitApiKey))
        {
            return _explicitApiKey;
        }

        string? geminiKey = System.Environment.GetEnvironmentVariable(
            "GEMINI_API_KEY"
        );
        if (!string.IsNullOrWhiteSpace(geminiKey)) return geminiKey;

        string? googleKey = System.Environment.GetEnvironmentVariable(
            "GOOGLE_API_KEY"
        );
        return string.IsNullOrWhiteSpace(googleKey) ? null : googleKey;
    }

    private static List<WebSearchItem> ExtractChunks(
        GenerateContentResponse response,
        int maxResults
    )
    {
        List<WebSearchItem> items = new();
        if (response.Candidates is null) return items;

        foreach (Candidate candidate in response.Candidates)
        {
            List<GroundingChunk>? chunks =
                candidate.GroundingMetadata?.GroundingChunks;
            if (chunks is null) continue;

            foreach (GroundingChunk chunk in chunks)
            {
                GroundingChunkWeb? web = chunk.Web;
                if (web is null || string.IsNullOrWhiteSpace(web.Uri))
                {
                    continue;
                }

                string title = web.Title ?? web.Domain ?? web.Uri;
                string snippet = web.Domain ?? string.Empty;
                items.Add(new WebSearchItem(title, web.Uri, snippet));
                if (items.Count >= maxResults) return items;
            }
        }

        return items;
    }

    #endregion
}
