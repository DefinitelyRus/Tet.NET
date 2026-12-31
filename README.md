# Swarm-It (TetNet)

A modular .NET 11 agentic framework with CLI, HTTP API, MCP server, programmatic agent profiles, and cross-platform tools.

## Subprojects

- **TetNet.Core**: Core models, `.env` API key loader (`EnvApiKeyStoreLoader`), agent profiles (`budgie`, `parrot`, `maya`), and service-wide rate-limit tracking (`JsonRateLimitStore`).
- **TetNet.Agent**: Agent execution loop, tool dispatch, and conversation management.
- **TetNet.Api**: ASP.NET Core HTTP API host (`/health`, `/tools`, `/run`) with Docker and Windows Service support.
- **TetNet.Cli**: Interactive/single-shot CLI and MCP server (`--mcp`) with `--profile`, `--await-rate-limit`, and `--env-file`.
- **TetNet.Tools.FileSystem / Git / Shell / WebSearch / Hid**: Built-in tool implementations, including cross-platform HID emulation (`AutoHotkeyHidBackend` on Windows, `YdotoolHidBackend` on Linux).

## Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download)
- `git`
- **Optional (Linux HID)**: `ydotool` and `ydotoold` with write access to `/dev/uinput`
- **Optional (Windows HID)**: AutoHotkey v2
- **Optional (Containers)**: Docker and Docker Compose

## Quick Start (from `~`)

```bash
# Clone and enter the repository
git clone https://github.com/DefinitelyRus/swarm-it.git ~/swarm-it && cd ~/swarm-it

# Create .env from the example and add your keys
cp .env.example .env
# Or use the interactive helper:
./scripts/add-api-key.sh

# Build and run the CLI
dotnet run --project src/TetNet.Cli -- --profile budgie --prompt "Hello!"

# Or run the HTTP API
dotnet run --project src/TetNet.Api
```

## `.env` Key Configuration

Store API keys in `.env` at the repository root (or pass `--env-file <path>`):

- `GEMINI_GPK`: Default/paid Gemini API key
- `GEMINI_GPK_FREE`: Free-tier Gemini API key
- `GOOGLE_API_KEY`: Optional fallback Gemini key
- `SERPER_GWA`: Serper web search key
- `FIRECRAWL_GWA`: Firecrawl key

## Agent Profiles

Profiles are defined in `config/profiles/*.json`:

- **`budgie`**: Uses `gemini-3.5-flash-lite` on `GEMINI_GPK_FREE`. Waits 60s on 1-minute limits; on day-long limits, waits/retries every 3h if `--await-rate-limit` is set, otherwise asks the user/parent agent to switch profiles.
- **`parrot`**: Uses `gemini-3.5-flash-lite` on `GEMINI_GPK_FREE` and automatically switches to `GEMINI_GPK` when rate-limited, retrying `GEMINI_GPK_FREE` after 60s (or 24h).
- **`maya`**: Uses `gemini-3.5-flash-lite` on `GEMINI_GPK` only; preferred for private Git repositories or personal information.

Service-wide rate-limit flags are stored in `data/rate-limits.json` (or `TETNET_RATE_LIMITS_PATH`) and fall back to in-memory storage if no writable path is available.

## Docker & OS Services

### Docker Compose

```bash
cd ~/swarm-it && docker compose up -d --build
```

`docker-compose.yml` mounts `./config` and `./personalities` read-only and `./data:/app/data` read-write so `rate-limits.json` persists across restarts.

### Linux (`systemd`)

```bash
sudo cp ~/swarm-it/deploy/tetnet-api.service /etc/systemd/system/
sudo systemctl daemon-reload && sudo systemctl enable --now tetnet-api
```

### Windows Service

```powershell
sc.exe create TetNetApi binPath= "C:\path\to\TetNet.Api.exe" start= auto
sc.exe start TetNetApi
```
