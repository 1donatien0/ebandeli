# Construit l'installateur d'Ebandeli : publication autonome en un seul fichier, puis Inno Setup 6.
# Usage : powershell -ExecutionPolicy Bypass -File installer\build.ps1 [-Iscc <chemin de ISCC.exe>]
param([string]$Iscc = '')

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$stage = Join-Path $PSScriptRoot 'stage'

if (Test-Path $stage) { Remove-Item -Recurse -Force $stage }
dotnet publish (Join-Path $root 'src\Ebandeli') -c Release -r win-x64 --self-contained `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o $stage
if ($LASTEXITCODE) { throw 'La publication a échoué.' }

if (-not $Iscc) {
    $Iscc = @(
        "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
        "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
    ) | Where-Object { Test-Path $_ } | Select-Object -First 1
}
if (-not $Iscc) { throw 'Inno Setup 6 est introuvable : installez-le, ou indiquez ISCC.exe avec -Iscc.' }

& $Iscc (Join-Path $PSScriptRoot 'ebandeli.iss')
if ($LASTEXITCODE) { throw "Inno Setup a échoué." }
Write-Host ('Installateur : ' + (Join-Path $PSScriptRoot 'output\ebandeli-setup.exe'))
