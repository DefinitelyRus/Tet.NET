# gemini-worker-agent

A modular .NET 10 (LTS) CLI and stdio MCP server that lets Antigravity or other
agents delegate elementary tasks to pay-as-you-go Gemini API models.

## Architecture

Each capability lives in its own `.csproj` under one solution
(`gemini-worker-agent.slnx`):

- `src/GeminiWorker.Core` — Shared contracts, models, config/personality
  loaders, logging, process execution, JSON helpers, and safety policy.
- `src/GeminiWorker.Agent` — `Google.GenAI` SDK adapter and multi-step
  tool-calling loop.
- `src/GeminiWorker.Tools.Shell` — Command execution (`pwsh`, `cmd`, or `sh`).
- `src/GeminiWorker.Tools.FileSystem` — Scoped read, list, search, and write.
- `src/GeminiWorker.Tools.WebSearch` — Search via Serper, Firecrawl, or Gemini
  Grounding, plus programmatic HTML crawl (`HtmlAgilityPack`) and Firecrawl
  scraping.
- `src/GeminiWorker.Tools.Hid` — AutoHotkey v2 script builder and runner.
- `src/GeminiWorker.Tools.Git` — Git status, diff, and commit tools.
- `src/GeminiWorker.Cli` — Entry point for single-shot CLI, REPL, batch, and `--mcp`.
- `tests/GeminiWorker.Tests` — Unit, integration, and compliance tests.

## API Keys & Environment Variables

Store multiple API keys (including multiple keys per provider) in
`config/api-keys.json` (gitignored; see `config/api-keys.example.json`), or
add entries interactively with:

```powershell
pwsh -File scripts/add-api-key.ps1
```

Select a specific entry with `--api-key <id>` or list entries with
`--list-keys`. If no JSON entry matches, the agent falls back to:

| Variable | Purpose |
| --- | --- |
| `GEMINI_API_KEY` | Gemini agent calls and Grounding search (`GOOGLE_API_KEY` fallback). |
| `SERPER_API_KEY` | Optional for Serper web search provider. |
| `FIRECRAWL_API_KEY` | Optional for Firecrawl web search and scrape/crawl. |

## Usage

```bash
# Single-shot CLI
gemini-worker-agent "Summarize error.log" --model gemini-2.5-flash --personality concise

# Structured JSON output
gemini-worker-agent "List C# files" --json --auto-approve

# Dry-run preview
gemini-worker-agent "Create note.txt" --dry-run

# Interactive REPL
gemini-worker-agent --repl

# Stdio MCP server
gemini-worker-agent --mcp --auto-approve

# Batch parallel execution
gemini-worker-agent --batch tasks.json --max-concurrency 4 --timeout 30 --json
```

## CLI Flags

- `--model <name>` — Override default Gemini model.
- `--personality <name>` — Select Markdown preset from `personalities/`.
- `--config <path>` — Path to `worker-config.json`.
- `--api-keys <path>` — Path to `api-keys.json`.
- `--api-key <id>` — Select a specific API key entry by ID or name.
- `--working-dir <path>` — Default working directory for tool runs.
- `--json` — Emit structured JSON result (including token usage and estimated cost) on stdout (logs go to stderr).
- `--batch <path>` — Run tasks from a JSON array or newline-delimited text file in parallel.
- `--max-concurrency <n>` — Maximum concurrent tasks in batch mode (default `4`).
- `--timeout <seconds>` — Default per-task timeout in seconds for batch mode.
- `--repl` — Start interactive chat session.
- `--mcp` — Run stdio JSON-RPC MCP server (`tools/list`, `tools/call`, including `delegate_task` and `batch_delegate`).
- `--auto-approve` — Approve non-blocked safety-checked tools automatically.
- `--dry-run` — Preview planned tool calls without executing side effects.
- `--unrestricted` — Bypass allowlist/blocklist safety checks.
- `--list-tools`, `--list-personalities`, `--list-models`, `--list-keys`, `--help`.

## MCP Integration

Add the server to your MCP client configuration:

```json
{
  "mcpServers": {
    "gemini-worker-agent": {
      "command": "E:\\projects\\software\\gemini-worker-agent\\src\\GeminiWorker.Cli\\bin\\Release\\net10.0\\gemini-worker-agent.exe",
      "args": ["--mcp", "--auto-approve"]
    }
  }
}
```

## Enforcement Rules

- [Code Style](docs/code_style.md)
- [Git Style](docs/git_style.md)
- [Anti-Codeslop](docs/anti-codeslop.md)
