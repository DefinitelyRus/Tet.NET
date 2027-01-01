# Swarm It!

Your AI agent probably uses frontier models for elementary tasks too often.
Why not delegate it to cheaper (or even free) models?
Swarm It allows your agents to call external agents&mdash;even ones from other providers&mdash;to perform tasks on their behalf.

You can even choose which agents to use for what purposes!
For example, the `budgie` profile targets a free Gemini API key (using `gemini-3.5-flash-lite`) and awaits API limits, so it's literally free!
If you prefer a bit more speed, `parrot` tries again using a paid Gemini key and tries the free one again later, after the rate limit passes.
But if you don't want your inputs to be used as training data, `maya` only uses the paid one&mdash;and it's still much cheaper than frontier models.
And if you want other behavior, you can configure them yourself!

It can be run via CLI, HTTP API, or MCP servers, deployed as a native system service or a Docker container, on both Windows and Linux.

> [!NOTE]
> This project is made almost entirely with Antigravity and earlier builds of Swarm It.
> It adheres strictly to the project's [Code Style](/docs/code_style.md) and [Anti-codeslop](/docs/anti-codeslop.md) guidelines, which aims to aid human-readability and maintainability.

> [!IMPORTANT]
> Non-Gemini models and providers are not yet supported, including local ones.
> Feel free to contribute if you want expanded support. :)

## Subprojects

- **Swarm.Core**: Core models, API key loader, agent profiles, and service-wide rate-limit tracking.
- **Swarm.Agent**: Agent execution loop, tool dispatch, and conversation management.
- **Swarm.Api**: ASP.NET Core HTTP API host with Docker and Windows Service support.
- **Swarm.Cli**: One-time interactive CLI and MCP server.
- **Swarm.Tools.\***: Built-in tools like git, shell, web search, file system access, and HID automation.

## Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download)
- [Git](https://git-scm.com/)
- **Linux HID automation** (Optional): `ydotool` and `ydotoold` with write access to `/dev/uinput`
- **Windows HID automation** (Optional): [AutoHotkey v2](https://www.autohotkey.com/)
- **Containers** (Optional): Docker and Docker Compose

## Quick Start

Here are commands you can use from your `/home/your_name/` or `C:/Users/YOUR_NAME/` folders to get started right away.

> [!IMPORTANT]
> These commands are for **bash**.
> All these actions can still be done on other shells like PowerShell, but you'll have to rewrite them first for your shell.
>
> If you're on Windows and have Git installed, search for "Git Bash" and run these commands there instead.

### 1. Clone the project

```bash
git clone https://github.com/DefinitelyRus/swarm-it.git ~/swarm-it
cd ~/swarm-it
```

### 2. Add your keys

Use the interactive helper.\
You may need to run this each time you want to add a new key.

```bash
./scripts/add-api-key.sh
```

Or, just create a new `.env` file and put your keys in it yourself.

```bash
cp .env.example .env
nano .env
```

### 3. Build and run

Build and run the CLI

```bash
dotnet run --project src/Swarm.Cli -- --profile budgie --prompt "Hello!"
```

Or, run the HTTP API

```bash
dotnet run --project src/Swarm.Api
```

## `.env` Key Configuration

Store API keys in `.env` at the repository root (or pass `--env-file <path>`):

- `GEMINI_GPK`: Default/paid Gemini API key
- `GEMINI_GPK_FREE`: Free-tier Gemini API key
- `GOOGLE_API_KEY`: Optional fallback Gemini key
- `SERPER_SWARM`: Serper web search key
- `FIRECRAWL_SWARM`: Firecrawl key

## Agent Profiles

Profiles are defined in `config/profiles/*.json`:

- **`budgie`**: Uses `gemini-3.5-flash-lite` on `GEMINI_GPK_FREE`.\
  Waits 60s on 1-minute limits; on day-long limits, waits/retries every 3h if `--await-rate-limit` is set, otherwise asks the user/parent agent to switch profiles.
- **`parrot`**: Uses `gemini-3.5-flash-lite` on `GEMINI_GPK_FREE`.\
  Automatically switches to `GEMINI_GPK` when rate-limited, retrying `GEMINI_GPK_FREE` after 60s (or 24h for day-long limits).
- **`maya`**: Uses `gemini-3.5-flash-lite` on `GEMINI_GPK` only.\
  Preferred for private Git repositories or personal information.

Service-wide rate-limit flags are stored in `data/rate-limits.json` (or `TETNET_RATE_LIMITS_PATH`) and fall back to in-memory storage if no writable path is available.

## Running as Background Services

### Docker Compose

```bash
cd ~/swarm-it && docker compose up -d --build
```

`docker-compose.yml` mounts `./config` and `./personalities` read-only, and `./data:/app/data` read-write so `rate-limits.json` persists across restarts.

### Linux Systemd Service

```bash
sudo cp ~/swarm-it/deploy/swarm-it-api.service /etc/systemd/system/
sudo systemctl daemon-reload && sudo systemctl enable --now swarm-it-api
```

### Windows Service

```powershell
sc.exe create SwarmApi binPath= "C:\path\to\Swarm.Api.exe" start= auto
sc.exe start SwarmApi
```
