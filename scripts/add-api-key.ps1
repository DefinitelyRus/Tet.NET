<#
.SYNOPSIS
    Interactively adds or updates an API key entry in config/api-keys.json.
#>

[CmdletBinding()]
param(
    [string]$ConfigPath = ""
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($ConfigPath)) {
    $ConfigPath = Join-Path $repoRoot "config\api-keys.json"
}

$configDir = Split-Path -Parent $ConfigPath
if (-not (Test-Path $configDir)) {
    New-Item -ItemType Directory -Path $configDir -Force | Out-Null
}

function Read-RequiredInput {
    param([string]$PromptText)

    while ($true) {
        $value = Read-Host $PromptText
        if (-not [string]::IsNullOrWhiteSpace($value)) {
            return $value.Trim()
        }
        Write-Host "Value cannot be empty. Please try again." -ForegroundColor Yellow
    }
}

Write-Host "=== Add API Key Entry ===" -ForegroundColor Cyan
Write-Host "Common platforms: gemini, serper, firecrawl"
$platform = (Read-RequiredInput -PromptText "Platform").ToLowerInvariant()
$name = Read-RequiredInput -PromptText "Display Name"
$id = Read-RequiredInput -PromptText "Unique ID (e.g. gemini-work)"

$description = ""
while ($true) {
    $description = Read-RequiredInput -PromptText "Purpose Description (max 120 chars)"
    if ($description.Length -le 120) {
        break
    }
    Write-Host "Description is $($description.Length) chars; max is 120." -ForegroundColor Yellow
}

$secureKey = Read-Host "API Key" -AsSecureString
$bstr = [System.Runtime.InteropServices.Marshal]::SecureStringToBSTR($secureKey)
try {
    $apiKey = [System.Runtime.InteropServices.Marshal]::PtrToStringAuto($bstr)
}
finally {
    [System.Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
}

if ([string]::IsNullOrWhiteSpace($apiKey)) {
    throw "API Key cannot be empty."
}

$defaultAnswer = Read-Host "Set as default for '$platform'? [y/N]"
$isDefault = $defaultAnswer.Trim().ToLowerInvariant() -in @("y", "yes")

$entries = New-Object System.Collections.ArrayList
if (Test-Path $ConfigPath) {
    $rawJson = Get-Content -Path $ConfigPath -Raw
    if (-not [string]::IsNullOrWhiteSpace($rawJson)) {
        $parsed = $rawJson | ConvertFrom-Json
        if ($null -ne $parsed.entries) {
            foreach ($item in $parsed.entries) {
                [void]$entries.Add([PSCustomObject]@{
                    id          = [string]$item.id
                    name        = [string]$item.name
                    platform    = [string]$item.platform
                    description = [string]$item.description
                    apiKey      = [string]$item.apiKey
                    isDefault   = [bool]$item.isDefault
                })
            }
        }
    }
}

$existing = $entries | Where-Object { $_.id -eq $id } | Select-Object -First 1
if ($null -ne $existing) {
    $overwrite = Read-Host "ID '$id' already exists. Overwrite? [y/N]"
    if ($overwrite.Trim().ToLowerInvariant() -notin @("y", "yes")) {
        Write-Host "Cancelled without changes." -ForegroundColor Yellow
        exit 0
    }
    [void]$entries.Remove($existing)
}

if ($isDefault) {
    foreach ($entry in $entries) {
        if ($entry.platform -eq $platform) {
            $entry.isDefault = $false
        }
    }
}

$newEntry = [PSCustomObject]@{
    id          = $id
    name        = $name
    platform    = $platform
    description = $description
    apiKey      = $apiKey
    isDefault   = $isDefault
}
[void]$entries.Add($newEntry)

$outputObj = [PSCustomObject]@{
    entries = @($entries)
}

$jsonOutput = $outputObj | ConvertTo-Json -Depth 5
Set-Content -Path $ConfigPath -Value $jsonOutput -Encoding UTF8

Write-Host "Saved API key '$id' ($platform) to $ConfigPath" -ForegroundColor Green
