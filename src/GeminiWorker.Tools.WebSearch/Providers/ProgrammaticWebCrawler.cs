using System.Net;
using System.Text;
using HtmlAgilityPack;

namespace GeminiWorker.Tools.WebSearch.Providers;

/// <summary>
/// Crawls web pages programmatically in C# using HttpClient and
/// HtmlAgilityPack, converting HTML to readable Markdown text.
/// </summary>
public sealed class ProgrammaticWebCrawler
{
    #region Constants

    private const int DefaultMaxCharsPerPage = 16000;

    private static readonly HashSet<string> SkippedTags =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "script",
            "style",
            "noscript",
            "svg",
            "template"
        };

    #endregion

    #region Fields

    private readonly HttpClient _httpClient;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of <see cref="ProgrammaticWebCrawler"/>.
    /// </summary>
    /// <param name="httpClient">HTTP client for fetching pages.</param>
    public ProgrammaticWebCrawler(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Crawls starting from <paramref name="startUrl"/> up to
    /// <paramref name="maxPages"/> same-host pages.
    /// </summary>
    /// <param name="startUrl">Initial HTTP or HTTPS URL.</param>
    /// <param name="maxPages">Maximum number of pages to visit.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Aggregated Markdown output from visited pages.</returns>
    public async Task<string> CrawlAsync(
        string startUrl,
        int maxPages = 1,
        CancellationToken ct = default
    )
    {
        if (!Uri.TryCreate(startUrl, UriKind.Absolute, out Uri? rootUri))
        {
            throw new ArgumentException($"Invalid URL: '{startUrl}'.");
        }

        int limit = maxPages < 1 ? 1 : maxPages;
        HashSet<string> visited = new(StringComparer.OrdinalIgnoreCase);
        Queue<Uri> queue = new();
        queue.Enqueue(rootUri);
        StringBuilder output = new();

        while (queue.Count > 0 && visited.Count < limit)
        {
            Uri current = queue.Dequeue();
            string normalized = current.GetLeftPart(UriPartial.Path);
            if (!visited.Add(normalized)) continue;

            string html = await _httpClient.GetStringAsync(current, ct);
            (string markdown, List<Uri> links) = ExtractPage(current, html);

            output.AppendLine($"## Page: {current}");
            output.AppendLine(markdown);
            output.AppendLine();

            foreach (Uri link in links)
            {
                bool sameHost = string.Equals(
                    link.Host,
                    rootUri.Host,
                    StringComparison.OrdinalIgnoreCase
                );
                if (!sameHost) continue;
                string linkKey = link.GetLeftPart(UriPartial.Path);
                if (!visited.Contains(linkKey)) queue.Enqueue(link);
            }
        }

        return output.ToString().TrimEnd();
    }

    /// <summary>
    /// Converts raw HTML into clean Markdown text and extracts links.
    /// </summary>
    /// <param name="pageUri">Base URI used to resolve relative links.</param>
    /// <param name="html">Raw HTML markup string.</param>
    /// <returns>Extracted Markdown text and discovered absolute URIs.</returns>
    public static (string Markdown, List<Uri> Links) ExtractPage(
        Uri pageUri,
        string html
    )
    {
        HtmlDocument doc = new();
        doc.LoadHtml(html);

        RemoveNoiseNodes(doc.DocumentNode);

        List<Uri> links = CollectLinks(doc.DocumentNode, pageUri);
        StringBuilder builder = new();
        HtmlNode body = doc.DocumentNode.SelectSingleNode("//body")
            ?? doc.DocumentNode;
        RenderNode(body, builder);

        string text = NormalizeWhitespace(builder.ToString());
        if (text.Length > DefaultMaxCharsPerPage)
        {
            text = text[..DefaultMaxCharsPerPage] + "\n... [truncated]";
        }

        return (text, links);
    }

    #endregion

    #region Private Helpers

    private static void RemoveNoiseNodes(HtmlNode root)
    {
        List<HtmlNode> toRemove = root.Descendants()
            .Where(node => SkippedTags.Contains(node.Name))
            .ToList();
        foreach (HtmlNode node in toRemove)
        {
            node.Remove();
        }
    }

    private static List<Uri> CollectLinks(HtmlNode root, Uri baseUri)
    {
        List<Uri> links = new();
        HtmlNodeCollection? anchors = root.SelectNodes("//a[@href]");
        if (anchors is null) return links;

        foreach (HtmlNode anchor in anchors)
        {
            string href = anchor.GetAttributeValue("href", string.Empty);
            if (string.IsNullOrWhiteSpace(href)) continue;
            if (!Uri.TryCreate(baseUri, href, out Uri? resolved)) continue;
            bool isHttp = resolved.Scheme == Uri.UriSchemeHttp
                || resolved.Scheme == Uri.UriSchemeHttps;
            if (isHttp) links.Add(resolved);
        }

        return links;
    }

    private static void RenderNode(HtmlNode node, StringBuilder builder)
    {
        if (node.NodeType == HtmlNodeType.Comment) return;
        if (node.NodeType == HtmlNodeType.Text)
        {
            string decoded = WebUtility.HtmlDecode(node.InnerText);
            if (!string.IsNullOrWhiteSpace(decoded))
            {
                builder.Append(decoded.Trim());
                builder.Append(' ');
            }
            return;
        }

        string tag = node.Name.ToLowerInvariant();
        if (tag is "h1" or "h2" or "h3" or "h4" or "h5" or "h6")
        {
            int level = tag[1] - '0';
            string hashes = new('#', level);
            builder.AppendLine();
            builder.Append($"{hashes} ");
            RenderChildren(node, builder);
            builder.AppendLine();
            return;
        }

        if (tag == "li")
        {
            builder.AppendLine();
            builder.Append("- ");
            RenderChildren(node, builder);
            return;
        }

        if (tag is "p" or "div" or "br" or "section" or "article")
        {
            builder.AppendLine();
            RenderChildren(node, builder);
            builder.AppendLine();
            return;
        }

        if (tag == "a")
        {
            string href = node.GetAttributeValue("href", string.Empty);
            string label = WebUtility.HtmlDecode(node.InnerText).Trim();
            if (!string.IsNullOrWhiteSpace(href) &&
                !string.IsNullOrWhiteSpace(label))
            {
                builder.Append($"[{label}]({href}) ");
                return;
            }
        }

        RenderChildren(node, builder);
    }

    private static void RenderChildren(HtmlNode node, StringBuilder builder)
    {
        foreach (HtmlNode child in node.ChildNodes)
        {
            RenderNode(child, builder);
        }
    }

    private static string NormalizeWhitespace(string input)
    {
        string[] rawLines = input.Split('\n');
        List<string> cleaned = new();
        bool previousBlank = false;

        foreach (string rawLine in rawLines)
        {
            string trimmed = rawLine.Trim();
            if (trimmed.Length == 0)
            {
                if (!previousBlank && cleaned.Count > 0)
                {
                    cleaned.Add(string.Empty);
                }
                previousBlank = true;
                continue;
            }

            cleaned.Add(trimmed);
            previousBlank = false;
        }

        return string.Join(Environment.NewLine, cleaned).Trim();
    }

    #endregion
}
