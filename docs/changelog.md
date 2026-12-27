# Changelog

A chronological record of all changes, updates, and additions made to this project.

## Guidelines

- The logs must be sorted reverse-chronologically (nearest-first).
- Descriptions and changes must be written in plain English (minimize techno-jargon).
- Don't be too concise but don't be too verbose either.
- Changelogs are not always 1:1 with Git changes.
- Use the format template.

## Format Template

```markdown
### 12/31/2099

An optional short description of the changes made on this day should be written in place of this text. It should be no more than 1-3 sentences long. The description may be skipped if the changes are minimal and self-explanatory.

Changes:

- <Change 1>
- <Change 2>
- [...]
```

## Logs

### 12/27/2026

Added repository guidelines, disclosures, CI workflow, publish script, documentation, and the new GeminiWorker.Api HTTP host.

Changes:

- Added `CONTRIBUTING.md` and `AI_DISCLOSURE.md` guidelines.
- Added CI workflow and publish script.
- Added `docs/changelog.md` tracking project updates.
- Added `GeminiWorker.Api` HTTP host with `/health`, `/tools`, `/run`, and `/batch` endpoints.

### 12/24/2026

Initial implementation of the modular .NET 10 worker agent, tools, CLI/MCP modes, batch execution, token tracking, and Git tooling.

Changes:

- Built the core solution with modular projects for the agent loop, shell, filesystem, web search/crawl, and AutoHotkey HID emulation.
- Added single-shot CLI, interactive REPL, and stdio MCP server (`delegate_task`) modes.
- Added multi-key JSON API key storage (`config/api-keys.json`) with interactive PowerShell and Bash setup scripts.
- Added parallel batch execution (`--batch`, `--max-concurrency`, `--timeout`, and `batch_delegate` MCP tool) with per-task timeouts and error isolation.
- Added token usage and estimated USD cost tracking across single-shot and batch runs.
- Added `GeminiWorker.Tools.Git` with `git_status`, `git_diff`, and `git_commit` tools.
- Added unit, integration, and repository compliance tests.
