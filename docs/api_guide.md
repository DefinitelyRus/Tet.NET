# API & Usage Guide

This document explains how to invoke `gemini-worker-agent` as a human user
(CLI and REPL), from another AI agent (MCP stdio server or single-shot JSON),
and from C# code.

## 1. Configuration & Keys

### API Key Store (`config/api-keys.json`)

Store one or more keys per platform in `config/api-keys.json` (see
`config/api-keys.example.json` for the schema).

Add keys interactively:

```powershell
# PowerShell (Windows, macOS, Linux)
pwsh -File scripts/add-api-key.ps1

# Bash (macOS, Linux, Git Bash)
./scripts/add-api-key.sh
```

Resolution order for any platform (`gemini`, `serper`, `firecrawl`):

1. Explicit entry matching `--api-key <id>` (or `apiKeyId` in MCP).
2. Entry with `isDefault: true` for that platform.
3. First entry for that platform.
4. Environment variable fallback (`GEMINI_API_KEY` / `GOOGLE_API_KEY`,
   `SERPER_API_KEY`, `FIRECRAWL_API_KEY`).

### Worker Config (`config/worker-config.json`)

Controls `defaultModel`, `defaultPersonality`, `maxIterations`,
`defaultTimeoutSeconds`, `autoHotkeyPath`, `knownModels`, `allowedPatterns`,
and `blockedPatterns`.

## 2. Human CLI Usage

### Single-Shot Mode

Pass a prompt as arguments or pipe text via stdin:

```powershell
gemini-worker-agent "Summarize this log" --model gemini-3.5-flash-lite --personality concise
Get-Content app.log | gemini-worker-agent "Find all errors"
```

### Structured JSON Output

Use `--json` to emit a machine-readable `AgentRunResult` on stdout while
routing logs to stderr:

```powershell
gemini-worker-agent "List C# files" --json --auto-approve
```

### Interactive REPL Mode

Start a local session with `--repl`:

```powershell
gemini-worker-agent --repl --model gemini-3.5-flash-lite --personality coder
```

REPL commands:

* `/model <name>` — Switch Gemini model.
* `/personality <name>` — Switch personality preset.
* `/mode <standard|auto|dry-run|unrestricted>` — Switch safety mode.
* `/tools` — List registered tools.
* `/help` — Show REPL commands.
* `/exit` — Quit the REPL.

### Inspection Flags

```powershell
gemini-worker-agent --list-tools
gemini-worker-agent --list-personalities
gemini-worker-agent --list-models
gemini-worker-agent --list-keys
gemini-worker-agent --help
```

## 3. Safety Modes

| Flag | Mode | Behavior |
| --- | --- | --- |
| *(default)* | `Standard` | Allows `allowedPatterns`; prompts for other checked tools (denies if non-interactive). |
| `--auto-approve` | `AutoApprove` | Approves checked tools unless matched by `blockedPatterns`. |
| `--dry-run` | `DryRun` | Previews checked actions (`[DRY-RUN]`) without executing side effects. |
| `--unrestricted` | `Unrestricted` | Bypasses allowlist and blocklist checks. |

## 4. Agent-to-Agent Invocation (MCP Stdio Server)

### Client Registration

Register `gemini-worker-agent` in your MCP client config:

```json
{
  "mcpServers": {
    "gemini-worker-agent": {
      "command": "E:\\projects\\software\\gemini-worker-agent\\src\\GeminiWorker.Cli\\bin\\Release\\net10.0\\gemini-worker-agent.exe",
      "args": [
        "--mcp",
        "--auto-approve",
        "--api-keys",
        "E:\\projects\\software\\gemini-worker-agent\\config\\api-keys.json"
      ]
    }
  }
}
```

### Supported JSON-RPC 2.0 Methods

* `initialize` — Returns protocol version `2024-11-05` and server info.
* `ping` — Health check returning `{}`.
* `tools/list` — Returns `delegate_task` plus all 8 registered worker tools.
* `tools/call` — Executes `delegate_task` or any registered tool directly.

### `delegate_task` Parameters

| Parameter | Required | Description |
| --- | --- | --- |
| `prompt` | Yes | Task prompt for the Gemini worker agent. |
| `model` | No | Gemini model override. |
| `personality` | No | Personality preset name from `personalities/`. |
| `apiKeyId` | No | Entry ID from `api-keys.json`. |
| `safetyMode` | No | `standard`, `auto`, `dry-run`, or `unrestricted`. |

### Direct MCP Example

```json
{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"web_search","arguments":{"query":"dotnet 10 lts","provider":"serper","maxResults":3}}}
```

## 5. Registered Worker Tools

| Tool Name | Safety | Purpose |
| --- | --- | --- |
| `shell_execute` | Checked | Run `pwsh`, `cmd`, or `sh` commands. |
| `fs_read_file` | Read | Read file text or a 1-based line range. |
| `fs_list_directory` | Read | List directory entries with glob filtering. |
| `fs_search_text` | Read | Search files by literal or regex query. |
| `fs_write_file` | Checked | Write or append UTF-8 text to a file. |
| `web_search` | Read | Search via `serper`, `grounding`, `firecrawl`, or `auto`. |
| `web_crawl` | Read | Crawl via `programmatic` (`HtmlAgilityPack`) or `firecrawl`. |
| `hid_autohotkey` | Checked | Run AutoHotkey v2 keyboard, mouse, or window scripts. |

## 6. Programmatic C# Usage

Reference `GeminiWorker.Core` and `GeminiWorker.Agent` to embed the worker:

```csharp
IConfigLoader configLoader = new JsonConfigLoader();
WorkerConfig config = configLoader.Load();
IApiKeyStoreLoader keyLoader = new JsonApiKeyStoreLoader();
IPersonalityLoader personalityLoader = new MarkdownPersonalityLoader();
ISafetyPolicy safetyPolicy = new PatternSafetyPolicy(config, prompt);
IGeminiClientAdapter client = new GoogleGenAiClientAdapter();

IWorkerAgent agent = new WorkerAgent(
    client,
    tools,
    safetyPolicy,
    personalityLoader,
    config,
    keyLoader
);

AgentRunRequest request = new(
    Prompt: "Summarize README.md",
    Model: "gemini-3.5-flash-lite",
    Personality: "concise",
    SafetyMode: SafetyMode.AutoApprove,
    ApiKeyId: "gemini-gpk"
);

AgentRunResult result = await agent.RunAsync(request);
```
