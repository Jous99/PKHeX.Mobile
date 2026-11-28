# Compila el APK de PKHeX Thor.
# Uso:  .\build.ps1              (Release, APK firmado con clave de depuración)
#       .\build.ps1 -Debug
# Variables opcionales: PKHEX_TOOLCHAIN (carpeta con dotnet/, jdk/ y android-sdk/).
param([switch]$Debug)

$ErrorActionPreference = 'Stop'
$T = if ($env:PKHEX_TOOLCHAIN) { $env:PKHEX_TOOLCHAIN } else { Join-Path $env:LOCALAPPDATA 'pkhex-toolchain' }
$dotnet = Join-Path $T 'dotnet\dotnet.exe'
if (-not (Test-Path $dotnet)) { $dotnet = 'dotnet' }

$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
$props = @()
if (Test-Path (Join-Path $T 'jdk')) { $props += "-p:JavaSdkDirectory=$(Join-Path $T 'jdk')" }
if (Test-Path (Join-Path $T 'android-sdk')) { $props += "-p:AndroidSdkDirectory=$(Join-Path $T 'android-sdk')" }

# AutoMod (Legalizar) vive en el submódulo external/PKHeX-Plugins.
if (-not (Test-Path (Join-Path $PSScriptRoot 'external\PKHeX-Plugins\PKHeX.Core.AutoMod\PKHeX.Core.AutoMod.csproj'))) {
    git -C $PSScriptRoot submodule update --init --recursive
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

$config = if ($Debug) { 'Debug' } else { 'Release' }
$proj = Join-Path $PSScriptRoot 'PKHeX.Mobile\PKHeX.Mobile.csproj'
$out = Join-Path $PSScriptRoot 'artifacts'

& $dotnet publish $proj -f net10.0-android -c $config -o $out @props
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Get-ChildItem $out -Filter '*-Signed.apk' | ForEach-Object { Write-Host "APK: $($_.FullName)" }
