# GeminiWorker.Cli

Executable entry point (`gemini-worker-agent`) composing all tool projects,
the Gemini agent, and the three invocation modes.

## Modes

- **Single-shot CLI** — Runs a prompt from arguments and/or piped stdin;
  supports `--json` structured output.
- **Interactive REPL** (`--repl`) — Supports `/model`, `/personality`, `/mode`,
  `/tools`, `/help`, and `/exit`.
- **MCP Stdio Server** (`--mcp`) — Speaks newline-delimited JSON-RPC 2.0
  (`initialize`, `ping`, `tools/list`, `tools/call`) exposing `delegate_task`
  plus every registered `IWorkerTool`. Redirects all `Log` output to stderr.

## Dependencies

- `GeminiWorker.Core`
- `GeminiWorker.Agent`
- `GeminiWorker.Tools.Shell`
- `GeminiWorker.Tools.FileSystem`
- `GeminiWorker.Tools.WebSearch`
- `GeminiWorker.Tools.Hid`
