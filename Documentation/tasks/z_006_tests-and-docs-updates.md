# Tasks 261231-005

## Current Status

Unit tests and documentation still reflect `api-keys.json`, Windows-only HID emulation, and manual foreground execution.

## Tasks Summary

1. Update Unit Tests for `.env` and Cross-Platform HID
2. Update Documentation for `.env`, Docker, and OS Services
3. Verify Build, Tests, and Docker Image

## Tasks

### Task 1: Update Unit Tests for `.env` and Cross-Platform HID

The new `EnvApiKeyStoreLoader`, Docker detection, and `YdotoolCommandBuilder` need automated test coverage.

Update `ConfigurationTests.cs` and `HidToolTests.cs`.

1. Update `tests/TetNet.Tests/ConfigurationTests.cs` to test `EnvApiKeyStoreLoader`:
    - Default keys (`GEMINI_API_KEY`, `SERPER_API_KEY`, `FIRECRAWL_API_KEY`)
    - Named keys (`<PLATFORM>_API_KEY_<ENTRY_ID>`)
    - Quotes, comments, `export ` prefix, and environment variable fallback
2. Update `tests/TetNet.Tests/HidToolTests.cs`:
    - Test `DOTNET_RUNNING_IN_CONTAINER=true` returning unavailable
    - Add `YdotoolCommandBuilder` unit tests

### Task 2: Update Documentation for `.env`, Docker, and OS Services

Users need updated setup instructions for `.env` keys, Docker/Compose, `systemd`, Windows Service, and `ydotool` / AutoHotkey.

Update `README.md`, `docs/api_guide.md`, and `docs/changelog.md`.

1. Update `README.md` with `.env` configuration, Docker/Compose usage, and `ydotool` / AutoHotkey requirements.
2. Update `docs/api_guide.md` with `systemd` setup (including `ydotoold` and `/dev/uinput` permissions) and Windows Service registration via `sc.exe create TetNetApi binPath= "C:\path\to\TetNet.Api.exe" start= auto`.
3. Update `docs/changelog.md` with the changes from all phases.

### Task 3: Verify Build, Tests, and Docker Image

All changes must pass the test suite and build cleanly in Docker.

Run the test suite and Docker build.

1. Run `dotnet test` to confirm all unit tests pass.
2. Run `docker build -t tetnet-api .` (if Docker daemon is available) to verify the container image builds cleanly.

## Affected File(s)

1. `tests/TetNet.Tests/ConfigurationTests.cs`
2. `tests/TetNet.Tests/HidToolTests.cs`
3. `README.md`
4. `docs/api_guide.md`
5. `docs/changelog.md`
