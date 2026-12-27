# GeminiWorker.Tests

Automated xUnit test suite covering safety policies, configuration loading,
agent tool-calling loops, shell/filesystem tools, web search/crawling,
AutoHotkey v2 script generation, CLI/MCP protocol handling, and repository
style compliance checks.

## Test Suites

- `SafetyPolicyTests` — `Standard`, `AutoApprove`, `DryRun`, `Unrestricted`,
  allowlist, and blocklist rules.
- `ConfigurationTests` — `JsonConfigLoader` and `MarkdownPersonalityLoader`.
- `WorkerAgentTests` — Multi-turn tool loop, model/personality overrides, and
  dry-run interception.
- `ShellAndFileSystemToolsTests` — Read, write, list, search, and shell echo.
- `WebSearchAndCrawlerTests` — Serper, Firecrawl, and programmatic HTML crawl.
- `HidToolTests` — AutoHotkey v2 script generation and escaping.
- `CliAndMcpTests` — Argument parsing and stdio JSON-RPC MCP handling.
- `RepositoryComplianceTests` — Automated audit of docs, per-`.csproj`
  `README.md` files, explicit typing (no `var`), `is null`/`is not null`,
  80-character line limit, and blank lines before `catch`.
