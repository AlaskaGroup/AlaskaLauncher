# Builds AlaskaLauncher-<version>-win-x64-Setup.exe.
#
#   1. publishes src/AlaskaLauncher          -> artifacts/release-<version>            (main executable)
#   2. publishes src/AlaskaLauncher.Launcher -> artifacts/release-<version>/Launcher.exe (bootstrapper)
#   3. compiles installer/AlaskaLauncher.nsi -> artifacts/AlaskaLauncher-<version>-win-x64-Setup.exe
#
# -SkipBuild reuses an existing artifacts/release-<version> folder.

[CmdletBinding()]
param(
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64',
    [switch]$SkipBuild,
    [switch]$NoRestore
)

$ErrorActionPreference = 'Stop'
$root = if ($PSScriptRoot) { Split-Path -Parent $PSScriptRoot } else { (Get-Location).Path }
Set-Location -LiteralPath $root

function Find-MakeNSIS {
    $command = Get-Command makensis.exe -ErrorAction SilentlyContinue
    if ($command) { return $command.Source }
    foreach ($path in @(
        "${env:ProgramFiles(x86)}\NSIS\makensis.exe",
        "$env:ProgramFiles\NSIS\makensis.exe",
        "$env:LOCALAPPDATA\electron-builder\Cache\nsis\nsis-3.0.4.1\Bin\makensis.exe"
    )) {
        if (Test-Path -LiteralPath $path) { return $path }
    }
    throw 'Install NSIS 3 and add makensis.exe to PATH.'
}

$compiler = Find-MakeNSIS
$version = (& dotnet msbuild 'src/AlaskaLauncher/AlaskaLauncher.csproj' -getProperty:Version).Trim()
if ($LASTEXITCODE -or !$version) { throw 'Could not read the project version' }
Write-Host "AlaskaLauncher $version"

$appDir  = Join-Path $root "artifacts\release-$version"
$bootDir = Join-Path $root "artifacts\boot-$version"
if ($version -notmatch '^0\.1\.[0-9]+$') { throw 'Unexpected release version' }
$restoreArgs = @()
if ($NoRestore) { $restoreArgs += '--no-restore' }

if (!$SkipBuild) {
    foreach ($dir in $appDir, $bootDir) {
        if (Test-Path -LiteralPath $dir) { Remove-Item -LiteralPath $dir -Recurse -Force }
    }
    New-Item -ItemType Directory -Path $appDir -Force | Out-Null

    Write-Host 'Publishing AlaskaLauncher...'
    & dotnet publish 'src/AlaskaLauncher' @restoreArgs -c $Configuration -r $Runtime --self-contained true -o $appDir
    if ($LASTEXITCODE) { throw 'dotnet publish src/AlaskaLauncher failed' }

    Write-Host 'Publishing Launcher bootstrapper...'
    & dotnet publish 'src/AlaskaLauncher.Launcher' @restoreArgs -c $Configuration -r $Runtime -o $bootDir
    if ($LASTEXITCODE) { throw 'dotnet publish src/AlaskaLauncher.Launcher failed' }

    $boot = Join-Path $bootDir 'Launcher.exe'
    if (!(Test-Path -LiteralPath $boot)) { throw "Missing $boot" }
    Copy-Item -LiteralPath $boot -Destination (Join-Path $appDir 'Launcher.exe') -Force
}

foreach ($file in 'AlaskaLauncher.exe', 'Launcher.exe') {
    if (!(Test-Path -LiteralPath (Join-Path $appDir $file))) { throw "Missing $file in $appDir" }
}

$setup = Join-Path $root "artifacts/AlaskaLauncher-$version-win-x64-Setup.exe"
$manifest = Join-Path $root "artifacts/uninstall-$version.nsh"
# Uninstall only the published files. Unrelated files and user data remain untouched.
$commands = @(
    foreach ($file in Get-ChildItem -LiteralPath $appDir -Recurse -File) {
        $name = $file.FullName.Substring($appDir.Length+1).Replace('$','$$')
        'Delete "$INSTDIR\' + $name + '"'
    }
    foreach ($dir in Get-ChildItem -LiteralPath $appDir -Recurse -Directory | Sort-Object FullName -Descending) {
        $name = $dir.FullName.Substring($appDir.Length+1).Replace('$','$$')
        'RMDir "$INSTDIR\' + $name + '"'
    }
)
Set-Content -LiteralPath $manifest -Encoding utf8BOM -Value $commands
& $compiler /V2 "/DVersion=$version" "/DSourceDir=$appDir" "/DOutput=$setup" "/DUninstallFiles=$manifest" (Join-Path $root 'installer\AlaskaLauncher.nsi')
if ($LASTEXITCODE -or !(Test-Path -LiteralPath $setup)) { throw 'NSIS build failed' }
$zip = Join-Path $root "artifacts/AlaskaLauncher-$version-win-x64-Portable.zip"
$archive = Join-Path $root ("artifacts/portable-" + [guid]::NewGuid() + ".zip")
[IO.Compression.ZipFile]::CreateFromDirectory($appDir,$archive)
$portable = [IO.Compression.ZipFile]::Open($archive,'Update')
try { $portable.CreateEntry('portable.flag') | Out-Null } finally { $portable.Dispose() }
Move-Item -LiteralPath $archive -Destination $zip -Force
Get-Item $setup,$zip | Select-Object Name,Length
