<#
.SYNOPSIS
    Interactively adds or updates an API key entry in .env.
#>
param(
    [string]$EnvPath
)

$repoRoot = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($EnvPath)) {
    $EnvPath = Join-Path $repoRoot ".env"
}

$platform = Read-Host "Platform (gemini, serper, firecrawl) [gemini]"
if ([string]::IsNullOrWhiteSpace($platform)) { $platform = "gemini" }
$platform = $platform.Trim().ToLowerInvariant()

$baseVar = switch ($platform) {
    "gemini"    { "GEMINI_GPK" }
    "serper"    { "SERPER_SWARM" }
    "firecrawl" { "FIRECRAWL_SWARM" }
    default     { "$($platform.ToUpperInvariant())_API_KEY" }
}

$entryId = Read-Host "Entry ID (leave blank for default)"
if (-not [string]::IsNullOrWhiteSpace($entryId)) {
    $varName = "${baseVar}_$($entryId.Trim().ToUpperInvariant())"
} else {
    $varName = $baseVar
}

$secureKey = Read-Host "API Key for $varName" -AsSecureString
$bstr = [System.Runtime.InteropServices.Marshal]::SecureStringToBSTR($secureKey)
$apiKey = [System.Runtime.InteropServices.Marshal]::PtrToStringAuto($bstr)
[System.Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)

if ([string]::IsNullOrWhiteSpace($apiKey)) {
    Write-Error "API Key cannot be empty."
    exit 1
}

if (-not (Test-Path $EnvPath)) {
    New-Item -ItemType File -Path $EnvPath -Force | Out-Null
}

$lines = Get-Content -Path $EnvPath -ErrorAction SilentlyContinue
if ($null -eq $lines) { $lines = @() }

$pattern = "^$([regex]::Escape($varName))="
$existingIndex = -1
for ($i = 0; $i -lt $lines.Count; $i++) {
    if ($lines[$i] -match $pattern) {
        $existingIndex = $i
        break
    }
}

$newLine = "$varName=`"$apiKey`""
if ($existingIndex -ge 0) {
    $confirm = Read-Host "$varName already exists in $EnvPath. Overwrite? (y/N)"
    if ($confirm -notmatch "^[Yy]$") {
        Write-Host "Aborted."
        exit 0
    }
    $lines[$existingIndex] = $newLine
} else {
    $lines += $newLine
}

Set-Content -Path $EnvPath -Value $lines -Encoding UTF8
Write-Host "Saved $varName to $EnvPath."
