# Builds artifacts/AlaskaLauncher-<version>-win-x64-Setup.exe without leaving per-release folders in artifacts/.
[CmdletBinding()]
param(
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64',
    [switch]$Portable,
    [switch]$NoRestore
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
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
if ($version -notmatch '^0\.1\.[0-9]+$') { throw 'Unexpected release version' }

$stage = Join-Path ([IO.Path]::GetTempPath()) ("alaska-build-" + [guid]::NewGuid().ToString('N'))
$appDir = Join-Path $stage 'release'
$bootDir = Join-Path $stage 'boot'
$manifest = Join-Path $stage 'uninstall.nsh'
$restoreArgs = @()
if ($NoRestore) { $restoreArgs += '--no-restore' }

try {
    New-Item -ItemType Directory -Path $appDir, $bootDir -Force | Out-Null

    Write-Host 'Publishing AlaskaLauncher...'
    & dotnet publish 'src/AlaskaLauncher' @restoreArgs -c $Configuration -r $Runtime --self-contained true -o $appDir
    if ($LASTEXITCODE) { throw 'dotnet publish src/AlaskaLauncher failed' }

    Write-Host 'Publishing Launcher bootstrapper...'
    & dotnet publish 'src/AlaskaLauncher.Launcher' @restoreArgs -c $Configuration -r $Runtime -o $bootDir
    if ($LASTEXITCODE) { throw 'dotnet publish src/AlaskaLauncher.Launcher failed' }

    $boot = Join-Path $bootDir 'Launcher.exe'
    if (!(Test-Path -LiteralPath $boot)) { throw "Missing $boot" }
    Copy-Item -LiteralPath $boot -Destination (Join-Path $appDir 'Launcher.exe') -Force

    foreach ($file in 'AlaskaLauncher.exe', 'Launcher.exe') {
        if (!(Test-Path -LiteralPath (Join-Path $appDir $file))) { throw "Missing $file in $appDir" }
    }

    $artifactsDir = Join-Path $root 'artifacts'
    New-Item -ItemType Directory -Path $artifactsDir -Force | Out-Null
    $setup = Join-Path $artifactsDir "AlaskaLauncher-$version-win-x64-Setup.exe"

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
    Set-Content -LiteralPath $manifest -Encoding UTF8 -Value $commands
    & $compiler /V2 "/DVersion=$version" "/DSourceDir=$appDir" "/DOutput=$setup" "/DUninstallFiles=$manifest" (Join-Path $root 'installer\AlaskaLauncher.nsi')
    if ($LASTEXITCODE -or !(Test-Path -LiteralPath $setup)) { throw 'NSIS build failed' }

    $outputs = @($setup)
    if ($Portable) {
        $zip = Join-Path $artifactsDir "AlaskaLauncher-$version-win-x64-Portable.zip"
        $archive = Join-Path $stage 'portable.zip'
        [IO.Compression.ZipFile]::CreateFromDirectory($appDir, $archive)
        $portableZip = [IO.Compression.ZipFile]::Open($archive, 'Update')
        try { $portableZip.CreateEntry('portable.flag') | Out-Null } finally { $portableZip.Dispose() }
        Move-Item -LiteralPath $archive -Destination $zip -Force
        $outputs += $zip
    }
    Get-Item $outputs | Select-Object Name, Length
}
finally {
    if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force -ErrorAction SilentlyContinue }
}
