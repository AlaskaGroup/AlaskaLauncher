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

## LarpCity emulators

New profiles start in English. A saved language choice is preserved. Home and Emulators offer
separate Install, Use and Delete actions for NVIDIA, AMD and Intel Arc. The installer checks
the GitHub SHA-256 digest and BUILD.txt before activating a package. Each GPU variant
has one active release in its own `runners/LarpCity-<GPU>` directory under the launcher data
folder. A different release of the same GPU variant updates that directory.

Select `game_scarlett_master.exe` once. The launcher synchronizes the directory to
`game-dir.txt` for every managed build and passes the selected executable to LarpCity.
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

## `Launcher.exe`

`Launcher.exe` is the recommended entry point. It locates `AlaskaLauncher.exe` next to itself,
one folder up, or at the path recorded by the installer, forwards its own command line, and
exits. If the application is missing it explains that instead of failing silently.

```text
Launcher.exe                 start AlaskaLauncher.exe
Launcher.exe --wait          start it and pass through its exit code (used by tooling)
```

## Data

At runtime the launcher keeps its data in `%LOCALAPPDATA%\AlaskaLauncher` — configuration,
logs and downloaded runner builds. Dropping an empty `portable.flag` next to
`AlaskaLauncher.exe` switches the launcher to portable mode and keeps everything beside the
executable instead.

## Launcher updates

See [the self-hosting guide](updates/README.md) for the optional HTTPS feed and local JSON check.

## Assets

`src/AlaskaLauncher/Assets` holds the brand artwork:

| File | Used for |
| --- | --- |
| `logo.ico` | Application icon (embedded in the executable and the installer), window icon. |
| `logo.png` | Sidebar. The animated vector logo is defined in LoadingWindow.cs. |
| `AlaskaLauncher-Discord.png` | Discord application avatar. |
| `brand.png` | Wide lockup shown on the settings page. |
| `sunset.png` | Quick Play banner. |
| `marina.png` | Launch banner. |
| `wetlands.png` | Multiplayer banner. |
| `scenes.jpg` | 3 × 4 sprite sheet cropped for the card banners. |
| `gero.png` | GeroMod6 mod preview. |
