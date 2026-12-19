# Builds the Windows installer and its auto-update manifest, without portable release archives.
[CmdletBinding()]
param(
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64',
    [ValidateSet('Auto','NSIS','Inno')][string]$Compiler = 'Auto',
    [switch]$NoRestore,
    [string]$UpdateBaseUrl = 'https://github.com/AlaskaGroup/AlaskaLauncher',
    [string]$ReleaseTag = ''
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
    return $null
}

function Find-InnoSetup {
    $command = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if ($command) { return $command.Source }
    foreach ($path in @(
        "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
        "$env:USERPROFILE\AppData\Local\Programs\Inno Setup 6\ISCC.exe",
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
        "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
    )) {
        if (Test-Path -LiteralPath $path) { return $path }
    }
    return $null
}

$nsis = $null
$inno = $null
if ($Compiler -ne 'Inno') {
    $nsis = Find-MakeNSIS
    if ($nsis) {
        try {
            & $nsis /VERSION
            if ($LASTEXITCODE -ne 0) { throw 'NSIS compiler could not start.' }
        } catch {
            if ($Compiler -eq 'NSIS') { throw }
            Write-Warning 'NSIS could not start; checking for Inno Setup.'
            $nsis = $null
        }
    }
}
if (!$nsis -and $Compiler -ne 'NSIS') { $inno = Find-InnoSetup }
if (!$nsis -and !$inno) { throw 'Install NSIS 3 or Inno Setup 6, or add its compiler to PATH.' }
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

    foreach ($file in 'AlaskaLauncher.exe', 'AlaskaLauncher.dll', 'Launcher.exe', 'AlaskaLauncher.Updater.exe', 'coreclr.dll', 'PresentationFramework.dll', 'GeroMod6.zip', 'GeroMod6.zip.json', 'GeroMod6-VehicleForge-Local.zip', 'Menyoo-Audio-LICENSE.txt', 'lang/en.json', 'lang/hu.json', 'lang/de.json') {
        if (!(Test-Path -LiteralPath (Join-Path $appDir $file))) { throw "Missing $file in $appDir" }
    }
    if (Test-Path -LiteralPath (Join-Path $appDir 'portable.flag')) { throw 'Unexpected portable flag in installer' }
    $bundle = Get-Content -LiteralPath (Join-Path $appDir 'GeroMod6.zip.json') -Raw | ConvertFrom-Json
    if ((Get-FileHash -LiteralPath (Join-Path $appDir 'GeroMod6.zip') -Algorithm SHA256).Hash -ne $bundle.Sha256) {
        throw 'GeroMod6 bundle SHA-256 mismatch'
    }

    $artifactsDir = Join-Path $root 'artifacts'
    New-Item -ItemType Directory -Path $artifactsDir -Force | Out-Null
    $setup = Join-Path $artifactsDir "AlaskaLauncher-$version-win-x64-Setup.exe"
    $candidate = Join-Path $stage (Split-Path -Leaf $setup)

    if ($nsis) {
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
    & $nsis /V2 /INPUTCHARSET UTF8 "/DVersion=$version" "/DSourceDir=$appDir" "/DOutput=$candidate" "/DUninstallFiles=$manifest" (Join-Path $root 'installer\AlaskaLauncher.nsi')
    if ($LASTEXITCODE -or !(Test-Path -LiteralPath $candidate)) { throw 'NSIS build failed' }
    } else {
        Write-Host 'Compiling Inno Setup installer...'
        $wizard = Join-Path $stage 'AlaskaLauncher-Wizard.exe'
        & $inno /Qp "/DAppVersion=$version" "/DSourceDir=$appDir" "/O$stage" '/FAlaskaLauncher-Wizard' (Join-Path $root 'installer\AlaskaLauncher.iss')
        if ($LASTEXITCODE -or !(Test-Path -LiteralPath $wizard)) { throw 'Inno Setup build failed' }
        $wizardHash = Join-Path $stage 'Wizard.sha256'
        [IO.File]::WriteAllText($wizardHash, (Get-FileHash -LiteralPath $wizard -Algorithm SHA256).Hash)
        $bridge = 'installer/InnoBridge/AlaskaLauncher.Setup.csproj'
        $bridgeOut = Join-Path $stage 'bridge'
        if ($NoRestore -and !(Test-Path 'installer/InnoBridge/obj/project.assets.json')) {
            & dotnet restore $bridge -r win-x64 --ignore-failed-sources -p:NuGetAudit=false
            if ($LASTEXITCODE) { throw 'Setup compatibility bridge restore failed' }
        }
        Write-Host 'Publishing Setup.exe with backward-compatible updater arguments...'
        & dotnet publish $bridge @restoreArgs -c $Configuration -r win-x64 --self-contained true -o $bridgeOut "-p:WizardPath=$wizard" "-p:WizardHashPath=$wizardHash"
        if ($LASTEXITCODE) { throw 'Setup compatibility bridge build failed' }
        Copy-Item -LiteralPath (Join-Path $bridgeOut 'AlaskaLauncher.Setup.exe') -Destination $candidate
        $check = Start-Process -FilePath $candidate -ArgumentList '--verify' -PassThru -Wait -WindowStyle Hidden
        if ($check.ExitCode -ne 0) { throw 'Setup payload or update argument verification failed' }
    }
    if (!(Test-Path -LiteralPath $candidate) -or (Get-Item -LiteralPath $candidate).Length -lt 1000000) { throw 'Missing or incomplete Windows Setup.exe' }
    Move-Item -LiteralPath $candidate -Destination $setup -Force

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
    $feedPath = Join-Path $artifactsDir 'latest.json'
    $feedJson = $feed | ConvertTo-Json -Depth 6
    [IO.File]::WriteAllText($feedPath, $feedJson, (New-Object System.Text.UTF8Encoding($false)))
    Get-Item $setup, $feedPath | Select-Object Name, Length
}
finally {
    if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force -ErrorAction SilentlyContinue }
}
