# Construit le paquet MSIX du Microsoft Store. Il n'est pas signé : Microsoft le signe après l'avoir vérifié.
# Usage : powershell -ExecutionPolicy Bypass -File installer\store\build.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$project = Join-Path $root 'src\Ebandeli\Ebandeli.csproj'
$stage = Join-Path $PSScriptRoot 'stage'
$output = Join-Path $root 'installer\output'
$package = Join-Path $output 'ebandeli-store.msix'

# makeappx et makepri viennent du SDK Windows ; à défaut, de son paquet NuGet officiel.
function Find-SdkTool([string]$name) {
    $arch = if ($env:PROCESSOR_ARCHITECTURE -eq 'ARM64') { 'arm64' } else { 'x64' }
    $nuget = Join-Path $PSScriptRoot 'sdk'
    foreach ($folder in "${env:ProgramFiles(x86)}\Windows Kits\10\bin", (Join-Path $nuget 'bin')) {
        $tool = Get-ChildItem (Join-Path $folder "10.*\$arch\$name") -ErrorAction SilentlyContinue | Sort-Object FullName | Select-Object -Last 1
        if ($tool) { return $tool.FullName }
    }
    if (Test-Path $nuget) { throw "$name est introuvable." }
    $zip = "$nuget.zip"
    Invoke-WebRequest 'https://www.nuget.org/api/v2/package/Microsoft.Windows.SDK.BuildTools/10.0.26100.1742' -OutFile $zip -UseBasicParsing
    Expand-Archive $zip $nuget
    Remove-Item $zip
    return Find-SdkTool $name
}

if (Test-Path $stage) { Remove-Item -Recurse -Force $stage }
dotnet publish $project -c Release -r win-x64 --self-contained -p:StoreBuild=true -p:DebugType=none -o $stage
if ($LASTEXITCODE) { throw 'La publication a échoué.' }

# Le Store exige que le dernier nombre de la version soit 0.
$version = ([xml](Get-Content $project -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
$manifest = (Get-Content (Join-Path $PSScriptRoot 'AppxManifest.xml') -Raw -Encoding UTF8).Replace('Version="0.0.0.0"', "Version=`"$version.0`"")
[IO.File]::WriteAllText((Join-Path $stage 'AppxManifest.xml'), $manifest)
Copy-Item (Join-Path $PSScriptRoot 'images') $stage -Recurse

# L'index des images permet à Windows de choisir la bonne taille.
$makepri = Find-SdkTool 'makepri.exe'
$config = Join-Path $PSScriptRoot 'priconfig.xml'
& $makepri createconfig /cf $config /dq fr /pv 10.0.0 /o
if ($LASTEXITCODE) { throw 'makepri createconfig a échoué.' }
# Sans cette section, toutes les tailles restent dans un seul index : le paquet n'est pas découpé.
$xml = [xml](Get-Content $config -Raw)
$xml.resources.RemoveChild($xml.resources.packaging) | Out-Null
$xml.Save($config)
& $makepri new /pr $stage /cf $config /mn (Join-Path $stage 'AppxManifest.xml') /of (Join-Path $stage 'resources.pri') /o
if ($LASTEXITCODE) { throw 'makepri new a échoué.' }
Remove-Item $config

New-Item -ItemType Directory -Force $output | Out-Null
& (Find-SdkTool 'makeappx.exe') pack /d $stage /p $package /o
if ($LASTEXITCODE) { throw 'makeappx a échoué.' }
Write-Host "Paquet : $package"
