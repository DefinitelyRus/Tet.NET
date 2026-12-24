using System.Text.Json;
using GeminiWorker.Core.Abstractions;
using GeminiWorker.Core.Helpers;
using GeminiWorker.Core.Models;
using GeminiWorker.Tools.WebSearch.Providers;

namespace GeminiWorker.Tools.WebSearch.Tools;

/// <summary>
/// Crawls or scrapes web pages using programmatic C# crawling or Firecrawl.
/// </summary>
public sealed class WebCrawlTool : IWorkerTool
{
    #region Fields

    private readonly ProgrammaticWebCrawler _crawler;
    private readonly FirecrawlSearchProvider _firecrawl;
    private readonly JsonElement _parametersSchema;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of <see cref="WebCrawlTool"/>.
    /// </summary>
    /// <param name="crawler">Programmatic HTML-to-Markdown crawler.</param>
    /// <param name="firecrawl">Firecrawl scraping provider.</param>
    public WebCrawlTool(
        ProgrammaticWebCrawler crawler,
        FirecrawlSearchProvider firecrawl
    )
    {
        _crawler = crawler;
        _firecrawl = firecrawl;
        _parametersSchema = BuildSchema();
    }

    #endregion

    #region Properties

    /// <inheritdoc />
    public string Name => "web_crawl";

    /// <inheritdoc />
    public string Description =>
        "Crawls or scrapes web pages using C# HtmlAgilityPack or Firecrawl.";

    /// <inheritdoc />
    public bool RequiresSafetyCheck => false;

    /// <inheritdoc />
    public JsonElement ParametersSchema => _parametersSchema;

    #endregion

    #region Public Methods

    /// <inheritdoc />
    public string DescribeAction(JsonElement arguments)
    {
        string url = JsonSchemaHelper.GetString(arguments, "url", string.Empty);
        string engine = JsonSchemaHelper.GetString(
            arguments,
            "engine",
            "programmatic"
        );
        return $"Crawl ({engine}): '{url}'";
    }

    /// <inheritdoc />
    public async Task<ToolExecutionResult> ExecuteAsync(
        JsonElement arguments,
        CancellationToken ct = default
    )
    {
        string url = JsonSchemaHelper.GetString(arguments, "url", string.Empty);
        if (string.IsNullOrWhiteSpace(url))
        {
            ToolExecutionResult emptyResult = new(
                Success: false,
                Output: string.Empty,
                ErrorMessage: "Missing required 'url' argument."
            );
            return emptyResult;
        }

        int maxPages = JsonSchemaHelper.GetInt(arguments, "maxPages", 1);
        string engine = JsonSchemaHelper.GetString(
            arguments,
            "engine",
            "programmatic"
        );

        try
        {
            bool useFirecrawl = string.Equals(
                engine,
                "firecrawl",
                StringComparison.OrdinalIgnoreCase
            );
            string output = useFirecrawl
                ? await _firecrawl.ScrapeMarkdownAsync(url, ct)
                : await _crawler.CrawlAsync(url, maxPages, ct);

            ToolExecutionResult okResult = new(
                Success: true,
                Output: output
            );
            return okResult;
        }

        catch (Exception ex)
        {
            ToolExecutionResult errorResult = new(
                Success: false,
                Output: string.Empty,
                ErrorMessage: $"Web crawl failed: {ex.Message}"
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
            ["url"] = JsonSchemaHelper.StringProp("Starting URL to crawl."),
            ["maxPages"] = JsonSchemaHelper.IntProp(
                "Maximum same-host pages for programmatic crawl."
            ),
            ["engine"] = JsonSchemaHelper.StringProp(
                "Crawl engine to use.",
                ["programmatic", "firecrawl"]
            )
        };
        return JsonSchemaHelper.BuildObjectSchema(props, ["url"]);
    }

    #endregion
}
