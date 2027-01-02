# Tasks 270102-07

## Current Status

`Swarm.Api` fails to find `.env` when running as a Windows Service or from a compiled output directory, causing `EnvApiKeyStoreLoader` to fall back to missing process environment variables.

## Tasks Summary

1. Copy `.env` on build and publish in `Swarm.Api.csproj`
2. Walk up parent directories in `EnvApiKeyStoreLoader.ResolvePath`
3. Support optional `EnvFile` configuration in `Swarm.Api`
4. Build and verify `/run` and CLI execution

## Tasks

### Task 1: Copy `.env` on build and publish in `Swarm.Api.csproj`

Compiled builds and published outputs do not include `.env` in `AppContext.BaseDirectory`.

Add a `<None>` item in `src/Swarm.Api/Swarm.Api.csproj` to copy `..\..\.env` to the output directory when it exists.

1. Open `src/Swarm.Api/Swarm.Api.csproj`.
2. Add `<None Include="..\..\.env" Link=".env" CopyToOutputDirectory="PreserveNewest" Condition="Exists('..\..\.env')" />` inside the `<ItemGroup>` that copies `config` and `personalities`.

### Task 2: Walk up parent directories in `EnvApiKeyStoreLoader.ResolvePath`

When a compiled build runs inside the repository tree without `.env` in `AppContext.BaseDirectory`, `ResolvePath` returns `null`.

Update `EnvApiKeyStoreLoader.ResolvePath` in `src/Swarm.Core/Configuration/EnvApiKeyStoreLoader.cs` to walk up parent directories from `AppContext.BaseDirectory` until it finds `.env` or reaches the filesystem root.

1. Open `src/Swarm.Core/Configuration/EnvApiKeyStoreLoader.cs`.
2. In `ResolvePath`, after checking `explicitPath`, `Directory.GetCurrentDirectory()`, and `AppContext.BaseDirectory`, iterate through `Directory.GetParent(...)` starting from `AppContext.BaseDirectory` and return the first existing `.env` file.

### Task 3: Support optional `EnvFile` configuration in `Swarm.Api`

Deployed services outside the repository tree need a way to specify an explicit `.env` path.

Update `ApiServiceFactory.Create` and `Swarm.Api/Program.cs` to accept an optional `envPath` from `builder.Configuration["EnvFile"]` and pass it to `EnvApiKeyStoreLoader.Load`.

1. Open `src/Swarm.Api/ApiServiceFactory.cs` and add `string? envPath = null` to `Create(...)`, passing it to `keyStoreLoader.Load(envPath)`.
2. Open `src/Swarm.Api/Program.cs` and pass `builder.Configuration["EnvFile"]` to `ApiServiceFactory.Create(...)`.

### Task 4: Build and verify `/run` and CLI execution

Verify that the solution builds cleanly and that `Swarm.Cli` / `Swarm.Api` can load `.env` from the project folder.

1. Run `dotnet build` on `src/Swarm.Api/Swarm.Api.csproj` and `src/Swarm.Cli/Swarm.Cli.csproj`.
2. Run `Swarm.Cli` with `--env-file .env --profile parrot` on a test prompt.

## Affected File(s)

1. `src/Swarm.Api/Swarm.Api.csproj`
2. `src/Swarm.Core/Configuration/EnvApiKeyStoreLoader.cs`
3. `src/Swarm.Api/ApiServiceFactory.cs`
4. `src/Swarm.Api/Program.cs`
