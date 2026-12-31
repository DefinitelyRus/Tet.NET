# Tasks 261231-003

## Current Status

Agents currently select a model and API key directly via `WorkerConfig` or CLI/API parameters, with no programmatic profile rules, fallback keys, or service-wide rate-limit tracking.

## Tasks Summary

1. Define Agent Profile Schema and JSON Config (`config/profiles/`)
2. Implement Service-Wide Per-Key Rate-Limit Store (`rate-limits.json`)
3. Implement Profile Execution & Fallback Policy Engine
4. Wire Profiles & `await-rate-limit` into CLI, API, and MCP

## Tasks

### Task 1: Define Agent Profile Schema and JSON Config (`config/profiles/`)

Behavior settings (model, primary key, fallback key, rate-limit policy, and privacy preference) must be defined programmatically rather than passed as LLM instructions.

Create `AgentProfile` models and load profile definitions from `config/profiles/*.json` at startup.

1. Create `AgentProfile` and `RateLimitPolicy` models in `src/TetNet.Core/Models/AgentProfile.cs`:
    - `Name` (e.g., `budgie`, `parrot`, `maya`)
    - `Model` (e.g., `gemini-3.5-flash-lite`)
    - `PrimaryKeyId` (e.g., `free` or `default`)
    - `FallbackKeyId` (optional, e.g., `paid` / `non-free`)
    - `MinuteLimitWaitSeconds` (default `60`)
    - `DayLimitRetryHours` (default `3` for `await-rate-limit`, or `24` for fallback recovery)
    - `PreferForPrivate` (boolean, e.g., `true` for `maya`)
2. Create `AgentProfileLoader` in `src/TetNet.Core/Configuration/AgentProfileLoader.cs` to load `config/profiles/*.json`.
3. Add default profile JSON files under `config/profiles/`:
    - `budgie.json`: `gemini-3.5-flash-lite` on free key; waits 60s on 1-minute limit; if `await-rate-limit` is set on day-long limit, retries when lifted (or every 3 hours), otherwise asks user/parent agent to switch profile.
    - `parrot.json`: `gemini-3.5-flash-lite` on free key; switches to non-free key on rate limit and tries returning to free key after 60s (or 24h if it fails again).
    - `maya.json`: `gemini-3.5-flash-lite` on non-free key only; preferred for private Git repositories or personal information.

### Task 2: Implement Service-Wide Per-Key Rate-Limit Store (`rate-limits.json`)

Rate-limit flags on each API key must apply service-wide across all conversations and survive service restarts.

Create a thread-safe `IRateLimitStore` backed by a separate JSON file (`config/rate-limits.json`).

1. Create `IRateLimitStore` in `src/TetNet.Core/Abstractions/IRateLimitStore.cs` and `KeyRateLimitState` in `src/TetNet.Core/Models/KeyRateLimitState.cs` (`Platform`, `KeyId`, `LimitType` [Minute/Day], `LimitedUntilUtc`, `LastError`).
2. Implement `JsonRateLimitStore` in `src/TetNet.Core/Configuration/JsonRateLimitStore.cs`:
    - Maintain an in-memory `ConcurrentDictionary<string, KeyRateLimitState>` for fast reads.
    - Persist updates to `config/rate-limits.json` with a lock/semaphore so concurrent requests do not corrupt the file.
    - Automatically clear expired entries when `LimitedUntilUtc <= DateTimeOffset.UtcNow`.

### Task 3: Implement Profile Execution & Fallback Policy Engine

The agent runner needs a programmatic wrapper that enforces profile rules, records rate limits, and handles retries or key fallbacks.

Create `ProfiledAgentRunner` (or middleware around `IAgentRunner`) in `src/TetNet.Core`.

1. Resolve the active `AgentProfile` from the explicit `--profile` / API `profile` parameter, or via programmatic pre-flight check (e.g., private Git remote or `isPrivate` flag selecting `maya`).
2. Before each model call, check `IRateLimitStore` for the profile's `PrimaryKeyId`:
    - If not rate-limited, use `PrimaryKeyId`.
    - If rate-limited and `FallbackKeyId` is configured (e.g., `parrot`), use `FallbackKeyId` until `LimitedUntilUtc` expires.
    - If rate-limited and no fallback is available (e.g., `budgie`):
        - For 1-minute limit: wait `MinuteLimitWaitSeconds` (60s) and retry the same prompt.
        - For day-long limit: if `await-rate-limit` is enabled, wait until `LimitedUntilUtc` (or retry every 3 hours); otherwise return a structured rate-limit result asking the user or parent agent to use another profile.
3. On HTTP 429 / rate-limit exceptions from the model provider, parse any `Retry-After` / reset timestamp if provided and update `IRateLimitStore`.

### Task 4: Wire Profiles & `await-rate-limit` into CLI, API, and MCP

Users and parent agents need to specify profiles and `await-rate-limit` from the CLI, HTTP API, and MCP tools.

Update `CliOptions`, `TetNet.Api`, and `McpServerRunner`.

1. Add `--profile <name>` and `--await-rate-limit` to `CliOptions.cs` and `CliArgumentsParser.cs`.
2. In `TetNet.Cli`, block with `Task.Delay` (respecting `CancellationToken`) when `await-rate-limit` triggers a wait.
3. In `TetNet.Api`, accept `profile` and `awaitRateLimit` in run requests; for long waits, track the run as a background job/status (`rate_limited_waiting`) so HTTP requests do not time out.
4. Update `McpServerRunner.cs` to expose `profile` and `await_rate_limit` parameters on the agent tool.

## Affected File(s)

1. `src/TetNet.Core/Models/AgentProfile.cs`
2. `src/TetNet.Core/Models/KeyRateLimitState.cs`
3. `src/TetNet.Core/Abstractions/IRateLimitStore.cs`
4. `src/TetNet.Core/Configuration/AgentProfileLoader.cs`
5. `src/TetNet.Core/Configuration/JsonRateLimitStore.cs`
6. `src/TetNet.Core/Services/ProfiledAgentRunner.cs`
7. `config/profiles/budgie.json`
8. `config/profiles/parrot.json`
9. `config/profiles/maya.json`
10. `src/TetNet.Cli/Parsing/CliOptions.cs`
11. `src/TetNet.Cli/Parsing/CliArgumentsParser.cs`
12. `src/TetNet.Api/Program.cs`
13. `src/TetNet.Cli/Modes/McpServerRunner.cs`
