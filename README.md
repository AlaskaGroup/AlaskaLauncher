# AlaskaLauncher

Windows launcher for **LarpCity** — library, install and version management, game settings,
local mods, save backups, Discord Rich Presence and performance tooling. Built with WPF on
.NET 8 (x64).

## Layout

| Path | What it is |
| --- | --- |
| `src/AlaskaLauncher` | The WPF application. Produces `AlaskaLauncher.exe`. |
| `src/AlaskaLauncher.Launcher` | Tiny bootstrapper. Produces `Launcher.exe`, which starts `AlaskaLauncher.exe`. |
| `installer/AlaskaLauncher.nsi` | NSIS 3 script for the Windows installer. |
| `installer/build-installer.ps1` | Publishes both executables and compiles the installer. |
| `tests/` | Console test projects; each one exits non-zero on failure. |
| `scripts/` | CI helpers (`windows.ps1` builds, tests and smoke-launches the app). |

## Build

```powershell
dotnet build AlaskaLauncher.sln -c Release
```

## Test

```powershell
./scripts/windows.ps1
```

That script builds the solution, runs every project in `tests/`, publishes a portable copy and
verifies that the window renders.

## Installer

The installer bundles a self-contained `AlaskaLauncher.exe`, the `Launcher.exe` bootstrapper,
the icon and the localisation files.

```powershell
# requires NSIS 3 (makensis.exe on PATH)
pwsh installer/build-installer.ps1
```

The result is `artifacts/AlaskaLauncher-<version>-win-x64-Setup.exe`. It offers English, German
and Hungarian, creates Start Menu and (optional) desktop shortcuts that point at `Launcher.exe`,
records the install path under `HKLM\Software\AlaskaLauncher`, and registers an uninstaller.

The NSIS Modern UI 2 wizard requests administrator approval and installs for all users
under the 64-bit `%ProgramFiles%\AlaskaLauncher` directory. Start the launcher normally
after installation. Each Windows account keeps its own data in `%LOCALAPPDATA%\AlaskaLauncher`.
The welcome page shows the destination, a Change link and a desktop shortcut checkbox
that starts checked. Selecting Next starts installation. The separate portable ZIP
includes `portable.flag`. Extract it to a writable folder and run `Launcher.exe`.
Pass `-SkipBuild` to reuse an existing `artifacts/release-<version>` folder.

Setup checks for an active launcher and tests the destination before copying files.
Close a running launcher before upgrading. If a folder is locked, Setup stays on the
destination page. It never switches to portable mode. Portable mode is available
separately through the ZIP archive.

## Versions

New profiles start in English. A saved language choice is preserved. Open Versions and
use the arrows to select NVIDIA, AMD or Intel Arc. Install or play the centered build.
The three-dot menu offers updates, activation and removal. The LarpCity installer checks
the configured SHA-256 digest and BUILD.txt before activating a hosted package. Each GPU variant
has one active release in its own `runners/LarpCity-<GPU>` directory under the launcher data
folder. A different release of the same GPU variant updates that directory.

For LarpCity, see the [package hosting guide](updates/larpcity.md). Without a matching
download URL, Install opens a local FULL ZIP picker. The three-dot menu also lets you
select a ZIP or locate an extracted installation.

Select [Vodka](https://github.com/skuza-oss/vodka/releases) from the port menu for its
Windows x64 build. The launcher verifies the GitHub SHA-256 digest of `vodka-win64.zip`
and installs it under `runners/Vodka`. The installer also verifies and downloads the
required and recommended Vodka runtimes beside it.
The mod manager and automatic save backups are specific to LarpCity.

Select `game_scarlett_master.exe` once. The launcher synchronizes the directory to
`game-dir.txt` for every managed build and passes the selected executable to the active port.
Deletion removes recorded package files. Saves, settings, mods and untracked files remain
under `runner-backups`. Manually located installations can be detached without deletion.
The previous single-runner folder remains available until a managed variant is selected.

## Interface

The left sidebar gives access to all pages. The menu button switches between icons and full
labels. Home cards select the matching Windows runner.
The launcher has a compact startup window with an indeterminate progress bar. At game
launch the logo stays visible for at least 1.2 seconds unless the runner exits, and closes
when the game caption appears or after 15 seconds. The blue arc takes 900 ms to draw
and holds for 1.5 seconds before repeating. The caption watcher only targets visible
windows of the launched runner and preserves text following the original name.

The Saves page has a port selector and remembers the chosen port. Refresh, Import and
Back up use that port's save tree, and the backup history shows each backup's source.
Migrate copies the whole selected save tree to another installed port after saving a
backup of the destination's previous saves; the source stays in place. Vodka saves are
read from its data folder beside the runner when present, otherwise from
`%LOCALAPPDATA%\larp\data`.

Game settings and Controls share one page through two tabs and a port selector for the
installed ports. LarpCity files are edited as before; Vodka uses its `settings.ini` and
its `bindings.ini` controls file.

## `Launcher.exe`

`Launcher.exe` is the recommended entry point. It locates `AlaskaLauncher.exe` next to itself,
one folder up, or at the path recorded by the installer, forwards its own command line, and
exits. If the application is missing it explains that instead of failing silently.

```text
Launcher.exe                 start AlaskaLauncher.exe
Launcher.exe --wait          start it and pass through its exit code (used by tooling)
```

## Mods and changelog

The Mods page shows installed LarpCity mods. Search by name and filter by enabled
state. Add mods opens the Portwatch catalog and hides installed entries. Local
imports remain available. Direct installation depends on a supported release asset.

Delete opens a confirmation with the registered files. The launcher moves unchanged
files into the runner's `.alaska-mods/history` folder. Modified files block removal.
Removing GeroMod6 also prevents automatic reinstallation on a runner update.
Installing the trusted bundle manually clears that preference.

The changelog lists releases from newest to oldest. Select a version in the timeline
to scroll to it, or scroll through the notes to follow the highlighted version.

## Data

At runtime the launcher keeps its data in `%LOCALAPPDATA%\AlaskaLauncher` — configuration,
logs and downloaded runner builds. Dropping an empty `portable.flag` next to
`AlaskaLauncher.exe` switches the launcher to portable mode and keeps everything beside the
executable instead.

## Launcher updates

See [the update publishing guide](updates/README.md) for the GitHub Releases feed.

## Assets

`src/AlaskaLauncher/Assets` holds the brand artwork:

| File | Used for |
| --- | --- |
| `logo.ico` | Application icon (embedded in the executable and the installer), window icon. |
| `logo.png` | Sidebar. The animated vector logo is defined in LoadingWindow.cs. |
| `AlaskaLauncher-Discord.png` | Discord application avatar. |
| `brand.png` | Wide lockup shown on the settings page. |
| `sunset.png` | Quick Play banner. |
| `Vice_City_01.jpg`, `Leonida_Keys_01.jpg` | Port cards, [Rockstar Games GTA VI screenshot gallery](https://www.rockstargames.com/VI/media/screenshots). |
| `marina.png` | Changelog banner. |
| `wetlands.png` | Versions and multiplayer banners. |
| `larpcity.png` | [LarpCity GitHub profile](https://github.com/larpcity) avatar. |
| `vodka.png` | [Vodka launcher icon](https://github.com/skuza-oss/vodka/tree/HEAD/launcher/src-tauri/icons). |
| `scenes.jpg` | 3 × 4 sprite sheet cropped for the card banners. |
| `gero.png` | GeroMod6 mod preview. |
