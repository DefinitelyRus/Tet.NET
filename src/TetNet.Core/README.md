# GeminiWorker.Core

Shared contracts, models, configuration/personality loaders, safety policy
engine, logging, process execution, and JSON schema helpers used by every other
project in `gemini-worker-agent`.

## Responsibilities

- **Abstractions** — `IWorkerTool`, `ISafetyPolicy`, `IConfirmationPrompt`,
  `IConfigLoader`, and `IPersonalityLoader`.
- **Models** — `WorkerConfig`, `SafetyMode`, `SafetyCheckRequest`,
  `SafetyDecision`, `PersonalityProfile`, `ToolExecutionResult`,
  `ToolCallRecord`, and agent conversation/run records.
- **Safety (`PatternSafetyPolicy`)** — Supports `Standard`, `AutoApprove`,
  `DryRun`, and `Unrestricted` modes with regex/substring allowlists and
  blocklists.
- **Configuration** — `JsonConfigLoader` (`config/worker-config.json`),
  `JsonApiKeyStoreLoader` (`config/api-keys.json` with env fallback), and
  `MarkdownPersonalityLoader` (`personalities/*.md`).
- **Helpers** — `Log` (with redirectable `TextWriter` for `--mcp`/`--json`),
  `ProcessRunner`, and `JsonSchemaHelper`.

## Dependencies

None (pure .NET 10 BCL).
