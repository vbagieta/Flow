<#
.SYNOPSIS
    Publikuje aplikację Flow (self-contained win-x64) i buduje instalator Windows (Inno Setup).
#>
param(
    [string]$DotnetPath = "$env:LOCALAPPDATA\Microsoft\dotnet\dotnet.exe"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$publishDir = Join-Path $root "publish\win-x64"

if (-not (Test-Path $DotnetPath)) { $DotnetPath = "dotnet" }

Write-Host "==> Publikowanie Flow (Release, win-x64, self-contained)..." -ForegroundColor Cyan
if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }

& $DotnetPath publish (Join-Path $root "src\Flow.App\Flow.App.csproj") `
    -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=false `
    -p:PublishReadyToRun=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -o $publishDir

if ($LASTEXITCODE -ne 0) { throw "Publikacja nie powiodła się." }

$isccCandidates = @(
    "$env:LOCALAPPDATA\Programs\Inno Setup\ISCC.exe",
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 7\ISCC.exe"
)
$iscc = $isccCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1

if ($iscc) {
    Write-Host "==> Budowanie instalatora (Inno Setup)..." -ForegroundColor Cyan
    & $iscc (Join-Path $PSScriptRoot "Flow.iss")
    if ($LASTEXITCODE -ne 0) { throw "Kompilacja instalatora Inno Setup nie powiodła się." }
    Write-Host "==> Gotowe! Instalator: $(Join-Path $PSScriptRoot 'output\Flow-Setup-1.0.0.exe')" -ForegroundColor Green
} else {
    Write-Warning "Nie znaleziono Inno Setup 6 (ISCC.exe). Aplikacja została opublikowana w: $publishDir"
}
