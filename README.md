<p align="center">
  <img src="docs/banner.png" alt="AlaskaLauncher" width="640">
</p>

# AlaskaLauncher

A Windows launcher for GTA VI ports. Install and update **LarpCity**, **Vodka** and **VIctory Bogdy**, edit their settings and controls, keep saves backed up and move them between ports.

<p align="center">
  <a href="https://github.com/AlaskaGroup/AlaskaLauncher/releases/latest">
    <img src="https://img.shields.io/badge/Download-Latest%20release-2ea44f?style=for-the-badge&logo=windows&logoColor=white" alt="Download the latest release">
  </a>
  <a href="https://github.com/AlaskaGroup/AlaskaLauncher/releases">
    <img src="https://img.shields.io/badge/Releases-All%20versions-181717?style=for-the-badge&logo=github&logoColor=white" alt="All releases">
  </a>
</p>

<p align="center"><sub>Windows x64 · English · Deutsch · Magyar</sub></p>

<p align="center"><img src="docs/screenshots/home.jpg" alt="AlaskaLauncher Home" width="820"></p>
<p align="center"><sub>The Home page — choose a runner, install it and play.</sub></p>

<table align="center">
  <tr>
    <td align="center"><img src="docs/screenshots/versions.jpg" alt="Versions page" width="400"><br><sub>Versions — LarpCity, Vodka and VIctory Bogdy</sub></td>
    <td align="center"><img src="docs/screenshots/game-settings.jpg" alt="Game settings" width="400"><br><sub>Game settings and Controls in one place</sub></td>
  </tr>
</table>

> **AlaskaLauncher does not include or download game files.** Use your own game copy.

## Ports

| Port | Notes |
| --- | --- |
| **LarpCity** | NVIDIA, AMD and Intel Arc Windows x64 builds. |
| **Vodka** | One Windows x64 build using Direct3D 12. |
| **VIctory Bogdy** | AMD Radeon and experimental NVIDIA Windows x64 build. |

## Quick start

1. Download the latest **Setup** from [Releases](https://github.com/AlaskaGroup/AlaskaLauncher/releases/latest) and run it. Windows asks for administrator permission. A portable ZIP is available on the same release page: extract it to a writable folder and run `Launcher.exe`.
2. Choose your **game folder** and `game_scarlett_master.exe` in the launcher.
3. Open **Versions**, select a port and install a build, then press **Play**.

## What it does

| Feature | Details |
| --- | --- |
| **Port manager** | Installs, updates, switches and removes LarpCity, Vodka and VIctory Bogdy runners. Downloads are checked against their published SHA-256 where available. |
| **Game settings** | Settings and Controls share one page, with a port selector for installed ports. LarpCity files are edited as before; Vodka uses its `settings.ini`. |
| **Controls** | Edit key bindings on the same page: LarpCity uses its controls profile editor, Vodka uses its `bindings.ini`. |
| **Saves** | Show the saves of the selected port, back up, import, restore, and migrate the whole save tree to another installed port. |
| **Automatic backups** | The active port's saves are backed up while you play and after the game exits. Backup history keeps each backup's source. |
| **Mods** | Browse the Portwatch catalog, import local mods, search, enable, disable or remove installed LarpCity mods. |
| **Discord Rich Presence** | Shows the game and launcher activity on Discord. |
| **Launcher updates** | Checks GitHub Releases after startup, downloads and verifies a new Setup automatically, then installs it on request or when the launcher closes. |
| **Languages** | English, Deutsch and Magyar. |

## Versions and game files

New profiles start in English; a saved language choice is preserved. Open **Versions** and use the arrows to switch between Vodka, LarpCity and VIctory Bogdy. For LarpCity select the NVIDIA, AMD or Intel Arc variant. Install or play the centered build. The three-dot menu offers updates, activation and removal.

The launcher keeps the selected game folder in sync for every managed build and passes the chosen `game_scarlett_master.exe` to the active port. Removing a runner keeps saves, settings and mods in `runner-backups`. A manually located installation can be detached without deleting it.

For LarpCity package sources, see the [package hosting guide](updates/larpcity.md). Without a matching download URL, Install opens a local FULL ZIP picker. The three-dot menu also lets you select a ZIP or locate an extracted installation.

## Saves

Open **Saves** and choose the port whose saves you want to see. The selection is remembered. Refresh, Import and Back up use that port's save tree, and the backup history shows the source of every backup.

**Migrate** copies the complete save tree to another installed port. The destination's previous saves are backed up first, and the source saves stay in place. Automatic backups are controlled by **Automatic backups** and **Automatic backup interval** in Settings.

Vodka saves are read from its data folder beside the runner when present, otherwise from `%LOCALAPPDATA%\larp\data`.

## Game settings and controls

**Game settings** has two tabs, **Settings** and **Controls**, plus a port selector for installed ports.

- LarpCity settings edit `settings.ini`, `menu_style.ini`, `options.ini` and `controls.ini`.
- Vodka settings edit its `settings.ini`; its Controls tab edits `bindings.ini`.

Changes are saved to the selected port's runner files. Some LarpCity settings have presets for quality, balanced rendering and lower texture detail.

## Mods and changelog

The Mods page shows installed LarpCity mods. Search by name, filter by enabled state, open the Portwatch catalog for new mods or import a local mod. Direct installation depends on a supported release asset.

Delete opens a confirmation with the registered files. The launcher moves unchanged files into the runner's `.alaska-mods/history` folder; modified files block removal. Removing GeroMod6 also prevents automatic reinstallation on a runner update.

The Changelog page lists releases from newest to oldest. Select a version to scroll to it, or scroll through the notes.

## Launcher updates

AlaskaLauncher checks GitHub Releases after startup. When a newer version is available, it downloads the Setup, verifies its size and SHA-256, and then:

- **Restart and update** installs it immediately and restarts the launcher.
- By default the downloaded update is installed automatically when the launcher closes.

Windows asks for administrator permission during installation. Portable copies open the download page instead of replacing themselves. Release publishing is described in the [update guide](updates/README.md).

## Data and portable mode

At runtime the launcher keeps its data in `%LOCALAPPDATA%\AlaskaLauncher`: configuration, logs, downloads and managed runners. Dropping an empty `portable.flag` next to `AlaskaLauncher.exe` switches it to portable mode, where the data stays beside the executable. The shortcuts start `Launcher.exe`, which locates and starts `AlaskaLauncher.exe`.

---

AlaskaLauncher is a community project and is not affiliated with Rockstar Games, Take-Two Interactive, the port authors, NVIDIA, AMD or Intel.
