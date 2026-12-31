# Tasks 261231-004

## Current Status

`TetNet.Api` currently runs only as a foreground console process and has no Docker image, `systemd` unit, or Windows Service integration.

## Tasks Summary

1. Add `Dockerfile` and `docker-compose.yml`
2. Add Linux `systemd` Service Unit
3. Add Windows Service Support to `TetNet.Api`

## Tasks

### Task 1: Add `Dockerfile` and `docker-compose.yml`

Deploying `TetNet.Api` in containers requires a multi-stage Dockerfile and a Compose configuration for `.env` and volume mounts.

Create `Dockerfile` and `docker-compose.yml` at the repository root.

1. Create `Dockerfile`:
    - Build stage (`mcr.microsoft.com/dotnet/sdk:10.0`): copy `.csproj` and `.slnx` files, run `dotnet restore`, copy source, and run `dotnet publish src/TetNet.Api/TetNet.Api.csproj -c Release -o /app/publish`.
    - Runtime stage (`mcr.microsoft.com/dotnet/aspnet:10.0`): install `git` (and `curl` if needed for healthchecks) via `apt-get`, set `ENV DOTNET_RUNNING_IN_CONTAINER=true` and `ENV ASPNETCORE_URLS=http://+:8080`, expose `8080`, and set `ENTRYPOINT ["dotnet", "TetNet.Api.dll"]`.
2. Create `docker-compose.yml`:
    - Define service `tetnet-api` building from `.`, with `env_file: .env`, `restart: unless-stopped`, and `ports: ["8080:8080"]`.
    - Mount `./config:/app/config:ro` and `./personalities:/app/personalities:ro`, plus a commented example `- /path/to/host/repos:/workspace` for agent file/git operations.

### Task 2: Add Linux `systemd` Service Unit

Linux hosts need a `systemd` unit file to run `TetNet.Api` as a persistent background service.

Create `deploy/tetnet-api.service`.

1. Add `[Unit]` with `After=network.target`.
2. Add `[Service]` with `WorkingDirectory=/opt/tetnet-api`, `EnvironmentFile=/opt/tetnet-api/.env`, `ExecStart=/usr/bin/dotnet /opt/tetnet-api/TetNet.Api.dll`, `Restart=always`, and `RestartSec=5`.
3. Add `[Install]` with `WantedBy=multi-user.target`.

### Task 3: Add Windows Service Support to `TetNet.Api`

Windows hosts need `Microsoft.Extensions.Hosting.WindowsServices` so `TetNet.Api` can run under the Windows Service Control Manager.

Add the NuGet package and call `UseWindowsService()` in `Program.cs`.

1. Add `Microsoft.Extensions.Hosting.WindowsServices` package reference to `src/TetNet.Api/TetNet.Api.csproj`.
2. Call `builder.Host.UseWindowsService();` in `src/TetNet.Api/Program.cs` (safe no-op when run interactively or on Linux).

## Affected File(s)

1. `Dockerfile`
2. `docker-compose.yml`
3. `deploy/tetnet-api.service`
4. `src/TetNet.Api/TetNet.Api.csproj`
5. `src/TetNet.Api/Program.cs`
