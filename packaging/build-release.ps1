param(
    [string]$Version = "0.1.0"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$publishDir = Join-Path $root "dist\publish-x64"
$portableStage = Join-Path $root "dist\portable-stage"
$releaseDir = Join-Path $root "dist\release"

$dotnet = if ($env:DOTNET_ROOT -and (Test-Path "$env:DOTNET_ROOT\dotnet.exe")) {
    "$env:DOTNET_ROOT\dotnet.exe"
} elseif (Test-Path "$env:LOCALAPPDATA\Microsoft\dotnet\dotnet.exe") {
    "$env:LOCALAPPDATA\Microsoft\dotnet\dotnet.exe"
} else {
    "dotnet"
}

Write-Host "=== 1. Running Unit Tests ==="
& $dotnet test (Join-Path $root "tests\PrismOverlay.Tests\PrismOverlay.Tests.csproj") -c Release -p:Platform=x64

Write-Host "=== 2. Publishing Self-Contained Release (win-x64) ==="
Remove-Item $publishDir, $portableStage, $releaseDir -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path $releaseDir | Out-Null

& $dotnet publish (Join-Path $root "src\PrismOverlay.App\PrismOverlay.App.csproj") `
    -c Release -r win-x64 --self-contained true -p:Platform=x64 -p:Version=$Version -o $publishDir

Write-Host "=== 3. Creating Portable Archive (Aether-Portable-x64.zip) ==="
New-Item -ItemType Directory -Force -Path $portableStage | Out-Null
Copy-Item "$publishDir\*" $portableStage -Recurse -Force
@"
Aether v$Version — Portable Edition (Windows 11 x64)
======================================================

Quick Start:
1. Extract this entire folder anywhere (e.g. Desktop or Documents).
2. Double-click Aether.exe to launch.
3. Global Hotkey: Alt + Space (or Ctrl + Alt + Space if Alt+Space is claimed).
4. Press Escape to dismiss the overlay (stays running in the System Tray).
5. Your personal data is stored locally in: %LocalAppData%\Aether\aether_data.db

Note: Aether.exe is currently unsigned; Windows SmartScreen may show a warning on first launch.
"@ | Set-Content (Join-Path $portableStage "QUICK_START.txt") -Encoding UTF8

$portableZip = Join-Path $releaseDir "Aether-Portable-x64.zip"
Compress-Archive -Path "$portableStage\*" -DestinationPath $portableZip -Force

Write-Host "=== 4. Building Windows Installer (Aether-Setup-x64.exe) ==="
$iscc = @(
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1

if ($iscc) {
    & $iscc "/DMyAppVersion=$Version" (Join-Path $PSScriptRoot "Aether.iss")
} else {
    Write-Warning "Inno Setup 6 (ISCC.exe) not found locally. Installer skipped."
}

Write-Host "=== 5. Generating SHA256SUMS.txt ==="
$checksumFile = Join-Path $releaseDir "SHA256SUMS.txt"
Get-ChildItem $releaseDir -File | Where-Object { $_.Name -ne "SHA256SUMS.txt" } | ForEach-Object {
    $hash = (Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $($_.Name)"
} | Set-Content $checksumFile -Encoding UTF8

Get-Content $checksumFile
