# Tasks 261231-002

## Current Status

API keys are currently stored in `config/api-keys.json` and loaded by `JsonApiKeyStoreLoader`. The CLI, API, MCP server, and setup scripts all reference the JSON format.

## Tasks Summary

1. Define `.env` Schema and Example File
2. Implement `EnvApiKeyStoreLoader` in `TetNet.Core`
3. Wire `EnvApiKeyStoreLoader` into API, CLI, and MCP
4. Update Setup Scripts for `.env`

## Tasks

### Task 1: Define `.env` Schema and Example File

API keys are stored in a JSON file, which is less standard for container and service deployments.

Replace `config/api-keys.example.json` with a root `.env.example` file and update `.gitignore`.

1. Update `.gitignore` to ignore `.env` and `.env.*`, while keeping `!.env.example`.
2. Replace `config/api-keys.example.json` with `.env.example` at the repository root.
3. Add commented placeholders in `.env.example` for:
    - `GEMINI_API_KEY` (and note `GOOGLE_API_KEY` as fallback)
    - `SERPER_API_KEY`
    - `FIRECRAWL_API_KEY`
    - An example named key: `GEMINI_API_KEY_WORK`

### Task 2: Implement `EnvApiKeyStoreLoader` in `TetNet.Core`

The core library needs a loader that reads `.env` files and environment variables while preserving named key (`entryId`) lookups.

Create `EnvApiKeyStoreLoader` implementing `IApiKeyStoreLoader`, and deprecate or remove `JsonApiKeyStoreLoader`.

1. Create `src/TetNet.Core/Configuration/EnvApiKeyStoreLoader.cs` implementing `IApiKeyStoreLoader`.
2. Implement `ResolvePath(string? explicitPath)` with this order:
    1. `explicitPath` (if provided and `File.Exists(explicitPath)` is true).
    2. `Path.Combine(Directory.GetCurrentDirectory(), ".env")`.
    3. `Path.Combine(AppContext.BaseDirectory, ".env")`.
3. Implement `.env` parsing rules:
    - Skip empty or whitespace-only lines and lines starting with `#`.
    - Strip an optional leading `export ` prefix.
    - Split on the first `=` into `key` and `value`, trimming `key`.
    - Strip matching surrounding single (`'...'`) or double (`"..."`) quotes from `value`, and unescape `\n` and `\"` inside double quotes.
    - Do not overwrite existing process environment variables when reading into `ApiKeysStore`.
4. Implement `ResolveKey(platform, entryId, explicitPath)` with this order:
    1. If `entryId` is specified, match `<PLATFORM>_API_KEY_<ENTRY_ID>` (or `entry.Id` / `entry.Name` case-insensitively).
    2. Default key for the platform (`<PLATFORM>_API_KEY`, or `GOOGLE_API_KEY` for `gemini`).
    3. First available key for the platform.
    4. Process environment variable fallback via `Environment.GetEnvironmentVariable`.
5. Remove or deprecate `src/TetNet.Core/Configuration/JsonApiKeyStoreLoader.cs`.
6. Update XML doc comments in `IApiKeyStoreLoader.cs` and `WorkerConfig.cs` to reference `.env` instead of `api-keys.json`.

### Task 3: Wire `EnvApiKeyStoreLoader` into API, CLI, and MCP

The application entry points still instantiate `JsonApiKeyStoreLoader` and document `api-keys.json` in CLI options.

Switch all factories to `EnvApiKeyStoreLoader` and update CLI arguments and help text.

1. Replace `new JsonApiKeyStoreLoader()` with `new EnvApiKeyStoreLoader()` in:
    - `src/TetNet.Api/ApiServiceFactory.cs`
    - `src/TetNet.Cli/Composition/WorkerServiceFactory.cs`
2. Update `src/TetNet.Cli/Parsing/CliArgumentsParser.cs` to support `--env-file <path>` (keep `--api-keys <path>` as a deprecated alias pointing to the same `CliOptions` property).
3. Update descriptions in `CliOptions.cs`, `Program.cs`, and `McpServerRunner.cs` to reference `.env` and `<PLATFORM>_API_KEY_<ENTRY_ID>`.

### Task 4: Update Setup Scripts for `.env`

The helper scripts currently write to `config/api-keys.json`.

Update both `add-api-key.sh` and `add-api-key.ps1` to read and update `<repo_root>/.env`.

1. Set the default target path to `<repo_root>/.env` in `scripts/add-api-key.sh` and `scripts/add-api-key.ps1`.
2. Prompt the user for `Platform` (`gemini`, `serper`, `firecrawl`), optional `Entry ID` (blank for default), and `API Key` (hidden input).
3. Compute the variable name: `<PLATFORM>_API_KEY` if default, or `<PLATFORM>_API_KEY_<ENTRY_ID>` (uppercased).
4. Read existing `.env` lines; if the variable already exists, prompt to overwrite and replace that line in place; otherwise append `VAR_NAME="value"` while preserving all other lines and comments.

## Affected File(s)

1. `.gitignore`
2. `.env.example`
3. `config/api-keys.example.json` (removed)
4. `src/TetNet.Core/Configuration/EnvApiKeyStoreLoader.cs`
5. `src/TetNet.Core/Configuration/JsonApiKeyStoreLoader.cs`
6. `src/TetNet.Core/Abstractions/IApiKeyStoreLoader.cs`
7. `src/TetNet.Core/Models/WorkerConfig.cs`
8. `src/TetNet.Api/ApiServiceFactory.cs`
9. `src/TetNet.Cli/Composition/WorkerServiceFactory.cs`
10. `src/TetNet.Cli/Parsing/CliArgumentsParser.cs`
11. `src/TetNet.Cli/Parsing/CliOptions.cs`
12. `src/TetNet.Cli/Program.cs`
13. `src/TetNet.Cli/Modes/McpServerRunner.cs`
14. `scripts/add-api-key.sh`
15. `scripts/add-api-key.ps1`
