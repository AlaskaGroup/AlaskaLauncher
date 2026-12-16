# Builds artifacts/AlaskaLauncher-<version>-win-x64-Setup.exe without leaving per-release folders in artifacts/.
[CmdletBinding()]
param(
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64',
    [switch]$Portable,
    [switch]$NoRestore,
    [string]$UpdateBaseUrl = 'https://github.com/AlaskaGroup/AlaskaLauncher',
    [string]$ReleaseTag = ''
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
if ($version -notmatch '^0\.[0-9]+\.[0-9]+$') { throw 'Unexpected release version' }

$stage = Join-Path ([IO.Path]::GetTempPath()) ("alaska-build-" + [guid]::NewGuid().ToString('N'))
$appDir = Join-Path $stage 'release'
$bootDir = Join-Path $stage 'boot'
$updaterDir = Join-Path $stage 'updater'
$manifest = Join-Path $stage 'uninstall.nsh'
$restoreArgs = @()
if ($NoRestore) { $restoreArgs += '--no-restore' }

try {
    New-Item -ItemType Directory -Path $appDir, $bootDir, $updaterDir -Force | Out-Null

    Write-Host 'Publishing AlaskaLauncher...'
    & dotnet publish 'src/AlaskaLauncher' @restoreArgs -c $Configuration -r $Runtime --self-contained true -o $appDir
    if ($LASTEXITCODE) { throw 'dotnet publish src/AlaskaLauncher failed' }

    Write-Host 'Publishing Launcher bootstrapper...'
    & dotnet publish 'src/AlaskaLauncher.Launcher' @restoreArgs -c $Configuration -r $Runtime -o $bootDir
    if ($LASTEXITCODE) { throw 'dotnet publish src/AlaskaLauncher.Launcher failed' }

    $boot = Join-Path $bootDir 'Launcher.exe'
    if (!(Test-Path -LiteralPath $boot)) { throw "Missing $boot" }
    Copy-Item -LiteralPath $boot -Destination (Join-Path $appDir 'Launcher.exe') -Force

    Write-Host 'Publishing AlaskaLauncher updater...'
    & dotnet publish 'src/AlaskaLauncher.Updater' @restoreArgs -c $Configuration -r $Runtime -o $updaterDir
    if ($LASTEXITCODE) { throw 'dotnet publish src/AlaskaLauncher.Updater failed' }

    $updater = Join-Path $updaterDir 'AlaskaLauncher.Updater.exe'
    if (!(Test-Path -LiteralPath $updater)) { throw "Missing $updater" }
    Copy-Item -LiteralPath $updater -Destination (Join-Path $appDir 'AlaskaLauncher.Updater.exe') -Force

    foreach ($file in 'AlaskaLauncher.exe', 'Launcher.exe', 'AlaskaLauncher.Updater.exe') {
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
    & $compiler /V2 /INPUTCHARSET UTF8 "/DVersion=$version" "/DSourceDir=$appDir" "/DOutput=$setup" "/DUninstallFiles=$manifest" (Join-Path $root 'installer\AlaskaLauncher.nsi')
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

    $baseUrl = $UpdateBaseUrl.TrimEnd('/')
    if (!$baseUrl.StartsWith('https://')) { throw 'UpdateBaseUrl must be an HTTPS URL' }
    $tag = if ($ReleaseTag) { $ReleaseTag } else { "v$version" }
    $releaseUrl = "$baseUrl/releases/download/$tag"
    $feed = [ordered]@{
        schema = 2
        channel = 'stable'
        version = $version
        publishedAt = [DateTimeOffset]::UtcNow.ToString('o')
        notesUrl = "$baseUrl/releases/tag/$tag"
        installer = [ordered]@{
            url = "$releaseUrl/$(Split-Path -Leaf $setup)"
            size = (Get-Item -LiteralPath $setup).Length
            sha256 = (Get-FileHash -Algorithm SHA256 -LiteralPath $setup).Hash.ToLowerInvariant()
        }
    }
    if ($Portable) {
        $feed.portable = [ordered]@{
            url = "$releaseUrl/$(Split-Path -Leaf $zip)"
            size = (Get-Item -LiteralPath $zip).Length
            sha256 = (Get-FileHash -Algorithm SHA256 -LiteralPath $zip).Hash.ToLowerInvariant()
        }
    }
    $feedPath = Join-Path $artifactsDir 'latest.json'
    $feedJson = $feed | ConvertTo-Json -Depth 6
    [IO.File]::WriteAllText($feedPath, $feedJson, (New-Object System.Text.UTF8Encoding($false)))
    $outputs += $feedPath
    Get-Item $outputs | Select-Object Name, Length
}
finally {
    if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force -ErrorAction SilentlyContinue }
}
