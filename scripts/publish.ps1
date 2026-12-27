param(
    [string]$Runtime = "win-x64",
    [string]$Configuration = "Release",
    [string]$OutputDir = "artifacts/publish"
)

$ErrorActionPreference = "Stop"

dotnet publish src/TetNet.Cli/TetNet.Cli.csproj `
    -c $Configuration `
    -r $Runtime `
    --self-contained true `
    -p:PublishSingleFile=true `
    -o "$OutputDir/$Runtime"

Write-Host "Published to $OutputDir/$Runtime"
