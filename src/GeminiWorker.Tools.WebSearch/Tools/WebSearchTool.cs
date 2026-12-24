using System.Text;
using System.Text.Json;
using GeminiWorker.Core.Abstractions;
using GeminiWorker.Core.Helpers;
using GeminiWorker.Core.Models;
using GeminiWorker.Tools.WebSearch.Abstractions;
using GeminiWorker.Tools.WebSearch.Models;

namespace GeminiWorker.Tools.WebSearch.Tools;

/// <summary>
/// Unified web search tool supporting Serper, Firecrawl, and Gemini Grounding.
/// </summary>
public sealed class WebSearchTool : IWorkerTool
{
    #region Fields

    private readonly IReadOnlyList<IWebSearchProvider> _providers;
    private readonly JsonElement _parametersSchema;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of <see cref="WebSearchTool"/>.
    /// </summary>
    /// <param name="providers">Ordered search provider backends.</param>
    public WebSearchTool(IReadOnlyList<IWebSearchProvider> providers)
    {
        _providers = providers;
        _parametersSchema = BuildSchema();
    }

    #endregion

    #region Properties

    /// <inheritdoc />
    public string Name => "web_search";

    /// <inheritdoc />
    public string Description =>
        "Searches the web using Serper, Firecrawl, or Gemini Grounding.";

    /// <inheritdoc />
    public bool RequiresSafetyCheck => false;

    /// <inheritdoc />
    public JsonElement ParametersSchema => _parametersSchema;

    #endregion

    #region Public Methods

    /// <inheritdoc />
    public string DescribeAction(JsonElement arguments)
    {
        string query = JsonSchemaHelper.GetString(
            arguments,
            "query",
            string.Empty
        );
        string provider = JsonSchemaHelper.GetString(
            arguments,
            "provider",
            "auto"
        );
        return $"Web search ({provider}): '{query}'";
    }

    /// <inheritdoc />
    public async Task<ToolExecutionResult> ExecuteAsync(
        JsonElement arguments,
        CancellationToken ct = default
    )
    {
        string query = JsonSchemaHelper.GetString(
            arguments,
            "query",
            string.Empty
        );
        if (string.IsNullOrWhiteSpace(query))
        {
            ToolExecutionResult emptyResult = new(
                Success: false,
                Output: string.Empty,
                ErrorMessage: "Missing required 'query' argument."
            );
            return emptyResult;
        }

        int maxResults = JsonSchemaHelper.GetInt(arguments, "maxResults", 5);
        if (maxResults <= 0) maxResults = 5;

        string requested = JsonSchemaHelper.GetString(
            arguments,
            "provider",
            "auto"
        );
        IWebSearchProvider? provider = SelectProvider(requested);
        if (provider is null)
        {
            string message =
                $"No configured web search provider for '{requested}'.";
            ToolExecutionResult unavailable = new(
                Success: false,
                Output: string.Empty,
                ErrorMessage: message
            );
            return unavailable;
        }

        try
        {
            WebSearchRequest request = new(query, maxResults);
            WebSearchResponse response = await provider.SearchAsync(
                request,
                ct
            );
            string formatted = FormatResponse(response);
            ToolExecutionResult okResult = new(
                Success: true,
                Output: formatted
            );
            return okResult;
        }

        catch (Exception ex)
        {
            ToolExecutionResult errorResult = new(
                Success: false,
                Output: string.Empty,
                ErrorMessage: $"Web search failed: {ex.Message}"
            );
            return errorResult;
        }
    }

    #endregion

    #region Private Helpers

    private static JsonElement BuildSchema()
    {
        Dictionary<string, object> props = new()
        {
            ["query"] = JsonSchemaHelper.StringProp("Search query text."),
            ["provider"] = JsonSchemaHelper.StringProp(
                "Search backend to use.",
                ["auto", "serper", "grounding", "firecrawl"]
            ),
            ["maxResults"] = JsonSchemaHelper.IntProp(
                "Maximum number of results to return."
            )
        };
        return JsonSchemaHelper.BuildObjectSchema(props, ["query"]);
    }

    private IWebSearchProvider? SelectProvider(string requested)
    {
        bool isAuto = string.Equals(
            requested,
            "auto",
            StringComparison.OrdinalIgnoreCase
        );
        if (!isAuto)
        {
            return _providers.FirstOrDefault(
                provider => string.Equals(
                    provider.Name,
                    requested,
                    StringComparison.OrdinalIgnoreCase
                )
            );
        }

        string[] priority = ["serper", "grounding", "firecrawl"];
        foreach (string name in priority)
        {
            IWebSearchProvider? match = _providers.FirstOrDefault(
                provider => provider.IsConfigured &&
                    string.Equals(
                        provider.Name,
                        name,
                        StringComparison.OrdinalIgnoreCase
                    )
            );
            if (match is not null) return match;
        }

        return null;
    }

    private static string FormatResponse(WebSearchResponse response)
    {
        StringBuilder builder = new();
        builder.AppendLine($"Provider: {response.Provider}");

        if (!string.IsNullOrWhiteSpace(response.Summary))
        {
            builder.AppendLine();
            builder.AppendLine(response.Summary.Trim());
        }

        if (response.Items.Count > 0)
        {
            builder.AppendLine();
            builder.AppendLine("Results:");
            foreach (WebSearchItem item in response.Items)
            {
                builder.AppendLine($"- {item.Title}");
                builder.AppendLine($"  URL: {item.Url}");
                if (!string.IsNullOrWhiteSpace(item.Snippet))
                {
                    builder.AppendLine($"  {item.Snippet}");
                }
            }
        }

        return builder.ToString().TrimEnd();
    }

    #endregion
}
