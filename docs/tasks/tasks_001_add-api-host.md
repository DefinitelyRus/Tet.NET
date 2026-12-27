# Tasks 261227-01

## Current Status

The solution has `GeminiWorker.Cli` for CLI, REPL, batch, and MCP modes, but no HTTP API host project.

## Tasks Summary

1. Create `GeminiWorker.Api` project and README
2. Implement `ApiServiceFactory` and Minimal API endpoints
3. Add unit/integration tests and verify with `dotnet test`
4. Commit changes and update `docs/changelog.md`

## Tasks

### Task 1: Create `GeminiWorker.Api` project and README

The solution needs a web host `.csproj` targeting `net10.0` with XML documentation enabled and a project `README.md` to satisfy `RepositoryComplianceTests`.

1. Create `src/GeminiWorker.Api/GeminiWorker.Api.csproj` using `Microsoft.NET.Sdk.Web`.
2. Add project references to `GeminiWorker.Core`, `GeminiWorker.Agent`, and all `GeminiWorker.Tools.*` projects.
3. Add `src/GeminiWorker.Api/GeminiWorker.Api.csproj` to `gemini-worker-agent.slnx`.
4. Create `src/GeminiWorker.Api/README.md`.

### Task 2: Implement `ApiServiceFactory` and Minimal API endpoints

The API host needs non-interactive service wiring and HTTP endpoints for health, tools, single-shot runs, and batch runs.

1. Create `src/GeminiWorker.Api/ApiServiceFactory.cs` with a non-interactive `IConfirmationPrompt`.
2. Implement `GET /health`, `GET /tools`, `POST /run`, and `POST /batch` in `src/GeminiWorker.Api/Program.cs`.
3. Keep all lines under 80 characters and add XML doc comments on public types and members.

### Task 3: Add unit/integration tests and verify with `dotnet test`

1. Add `tests/GeminiWorker.Tests/ApiHostTests.cs` to test the non-interactive prompt and service wiring.
2. Run `dotnet test` and confirm all tests pass.

### Task 4: Commit changes and update `docs/changelog.md`

1. Commit changes in logical groups on `dev`.
2. Update `docs/changelog.md` with the `12/27/2026` entry.

## Affected File(s)

1. `src/GeminiWorker.Api/GeminiWorker.Api.csproj`
2. `src/GeminiWorker.Api/README.md`
3. `src/GeminiWorker.Api/ApiServiceFactory.cs`
4. `src/GeminiWorker.Api/Program.cs`
5. `tests/GeminiWorker.Tests/ApiHostTests.cs`
6. `docs/changelog.md`
