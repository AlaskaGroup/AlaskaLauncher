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

1. Download the latest **Setup** from [Releases](https://github.com/AlaskaGroup/AlaskaLauncher/releases/latest) and run it. Windows asks for administrator permission.
2. Choose your **game folder** and `game_scarlett_master.exe` in the launcher.
3. Open **Versions**, select a port and install a build, then press **Play**.

## What it does

| Feature | Details |
| --- | --- |
| **Port manager** | Installs, updates, switches and removes LarpCity, Vodka and VIctory Bogdy runners. Downloads are checked against their published SHA-256 where available. |
| **Game settings** | Settings and Controls share one page and use the shared port selector in the bottom-right corner. LarpCity files are edited as before; Vodka uses its `settings.ini`. |
| **Controls** | Edit key bindings on the same page: LarpCity uses its controls profile editor, Vodka uses its `bindings.ini`. |
| **Saves** | Show the saves of the selected port, back up, import, restore, and migrate the whole save tree into it from another installed port. |
| **Automatic backups** | The active port's saves are backed up while you play and after the game exits. Backup history keeps each backup's source. |
| **Mods** | The Mods page follows the selected port. Browse the Portwatch catalog, import local mods, search, enable, disable or remove mods; the bundled GeroMod6 is available on Vodka and supported LarpCity builds and cannot be deleted. |
| **Custom vehicle previews** | Vehicles → Custom Vehicles in GeroMod6 includes the Patriot (Hummer) Limo and BF Ramp Buggy with a studio view and a head-on front view. See [custom vehicles](docs/custom-vehicles.md). |
| **Discord Rich Presence** | Shows the game and launcher activity on Discord. |
| **Launcher updates** | At startup it checks GitHub Releases; a newer Setup is downloaded, verified, installed and the launcher restarts automatically. |
| **Languages** | English, Deutsch and Magyar. |

## Versions and game files

New profiles start in English; a saved language choice is preserved. Open **Versions** and use the arrows to switch between Vodka, LarpCity and VIctory Bogdy. For LarpCity select the NVIDIA, AMD or Intel Arc variant. Install or play the centered build. The three-dot menu offers updates, activation and removal.

The launcher keeps the selected game folder in sync for every managed build and passes the chosen `game_scarlett_master.exe` to the active port. Removing a runner keeps saves, settings and mods in `runner-backups`. A manually located installation can be detached without deleting it.

For LarpCity package sources, see the [package hosting guide](updates/larpcity.md). Without a matching download URL, Install opens a local FULL ZIP picker. The three-dot menu also lets you select a ZIP or locate an extracted installation.

## Saves

Open **Saves** and choose the port in the bottom-right selector. The selector is shared with Versions, Mods and Game settings, and the choice is remembered. Refresh, Import and Back up use that port's save tree, and the backup history shows the source of every backup.

Select the destination port first, then choose **Migrate from…** and pick the source port. The complete save tree is copied into the selected destination. Its previous saves are backed up first, and the source saves stay in place. Automatic backups are controlled by **Automatic backups** and **Automatic backup interval** in Settings.

Vodka saves are read from its data folder beside the runner when present, otherwise from `%LOCALAPPDATA%\larp\data`.

## Game settings and controls

**Game settings** has two tabs, **Settings** and **Controls**, and uses the shared port selector in the bottom-right corner.

- LarpCity settings edit `settings.ini`, `menu_style.ini`, `options.ini` and `controls.ini`.
- Vodka settings edit its `settings.ini`; its Controls tab edits `bindings.ini`.

Changes are saved to the selected port's runner files. Some LarpCity settings have presets for quality, balanced rendering and lower texture detail.

The **Resolution** choice includes 2560x1080 as well. LarpCity reads it from its `settings.ini`; VODKA applies its output size at launch, so the launcher passes `LARP_RESOLUTION` and clears it for `default`. Sizes outside VODKA's own list use its built-in VI-Ultrawide patches through `ultrawide/uw-options.ini` (other options there are kept). The port chosen in the shared bottom-right selector is also the port the home **Play** button launches.

## Mods and changelog

The Mods page shows the installed mods of the selected port. Search by name, filter by enabled state, open the Portwatch catalog for new mods or import a local mod. Installed catalog entries are marked **Installed** in Add mods and open the Mods page for switching on or off or removal.

**Menyoo DX12** is installed without a manual custom setup: the downloaded release is unpacked by the official Menyoo installer in its non-interactive mods mode, with both the trainer and Co-Op included. The files stay in the selected runner's `mods` folder and can be switched on or off or removed from Mods like any other installed mod.

**4PlayersCoop** is installed automatically for Vodka as well: its host files are placed beside `vodka.exe`. While it is enabled, **Play** starts the co-op host (`vodka-coop.exe`) with the co-op environment; switching it off in Mods launches the normal Vodka runner again. Release v2.0.0 targets VODKA v0.7.3 and GTA VI 1.0.2.1.

**GeroMod6** is bundled with the launcher. It appears in Mods on LarpCity and Vodka, where it can be switched on or off but cannot be deleted. Delete for other mods opens a confirmation with the registered files; the launcher moves unchanged files into the runner's `.alaska-mods/history` folder, and modified files block removal.

Native mod packages are installed only into the **selected port's `mods` folder**. A package may be a release ZIP or a single DLL, ASI or Luau file. `mods/`, `plugins/` and `bin/plugins/` wrappers are mapped into that same folder, Luau scripts go under `mods/scripts`, and installers, executables, documentation and unrelated release components in the archive are skipped rather than blocking the installation. Nothing is written into the game folder, beside the runner executable or into another port.

The bundled `GeroMod6-VehicleForge-Local.zip` source projects are installed automatically at startup into `%LOCALAPPDATA%\VehicleForge\Projects\GeroMod6-VehicleForge-Local`, and a changed archive in a newer launcher replaces that folder. They are Vehicle Forge Studio source projects (`patriot` and `icedcreamvan` `.vehicle` + `.glb` files), not compiled game packages; see [custom vehicles](docs/custom-vehicles.md) for the remaining Vehicle Forge compile step.

Vodka uses [ViceHook 0.15.0](https://github.com/0x000NULL/vicehook/releases/tag/v0.15.0) to draw the menu inside the game frame in fullscreen. The launcher defaults to `in_frame=1` under `[overlay]` in Vodka's `mods/ViceHook.ini`. An explicit `in_frame=0` keeps the separate window. Restart the game after changing this setting. LarpCity retains its original DLL. When repackaging, keep the default DLL in `GeroMod6/ViceHook.dll`, the Vodka DLL in `GeroMod6/Vodka/ViceHook.dll` and the accompanying license and notice files.

The Changelog page lists releases from newest to oldest. Select a version to scroll to it, or scroll through the notes.

See [CHANGELOG.md](CHANGELOG.md) for the written v0.3.0 release summary.

## Launcher updates

At startup AlaskaLauncher checks GitHub Releases. When a newer version is available, it downloads the Setup, verifies its size and SHA-256, closes the launcher, installs the update, then starts the new launcher. The **Check on startup** setting can turn the automatic startup check off; the manual check remains available in Settings.

Windows asks for administrator permission during installation. Release publishing is described in the [update guide](updates/README.md).

## Data

At runtime the launcher keeps its data in `%LOCALAPPDATA%\AlaskaLauncher`: configuration, logs, downloads and managed runners. The shortcuts start `Launcher.exe`, which locates and starts `AlaskaLauncher.exe`.

---

AlaskaLauncher is a community project and is not affiliated with Rockstar Games, Take-Two Interactive, the port authors, NVIDIA, AMD or Intel.
