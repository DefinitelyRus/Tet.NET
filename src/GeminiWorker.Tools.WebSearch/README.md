# GeminiWorker.Tools.WebSearch

Provides multi-backend web search (`web_search`) and web crawling/scraping
(`web_crawl`).

## Search Backends (`web_search`)

- **Serper** (`serper`) — Google SERP API using `SERPER_API_KEY`.
- **Gemini Grounding** (`grounding`) — Google Search grounding via
  `Google.GenAI` using `GEMINI_API_KEY` or `GOOGLE_API_KEY`.
- **Firecrawl** (`firecrawl`) — Firecrawl search API using `FIRECRAWL_API_KEY`.
- `provider: "auto"` chooses the first configured backend in order:
  `serper` -> `grounding` -> `firecrawl`.

## Crawl Engines (`web_crawl`)

- **Programmatic** (`programmatic`) — Pure C# `HttpClient` + `HtmlAgilityPack`
  same-host BFS crawler converting HTML to clean Markdown.
- **Firecrawl** (`firecrawl`) — Calls Firecrawl `/v1/scrape` for Markdown.

## Dependencies

- `GeminiWorker.Core`
- `Google.GenAI` (`2.7.0`)
- `HtmlAgilityPack` (`1.13.2`)
