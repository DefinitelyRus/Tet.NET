# GeminiWorker.Agent

Integrates the official `Google.GenAI` .NET SDK (v2.7.0) and runs the
multi-turn tool-calling loop with model selection, personality injection, and
safety policy enforcement.

## Responsibilities

- **`IGeminiClientAdapter` / `GoogleGenAiClientAdapter`** — Translates agent
  history, personality system instructions, and `IWorkerTool` schemas into
  `Google.GenAI` calls. Reads `GEMINI_API_KEY` (with `GOOGLE_API_KEY`
  fallback).
- **`IWorkerAgent` / `WorkerAgent`** — Runs up to `WorkerConfig.MaxIterations`
  tool-calling steps, checks `ISafetyPolicy` before executing tools, and
  records every invocation (including dry-run previews).

## Dependencies

- `GeminiWorker.Core`
- `Google.GenAI` (`2.7.0`)
