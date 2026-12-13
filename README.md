# MelonLauncher

Windows 10/11 x64 · 0.1.3 development build · C# / WPF / .NET 8

This private evaluation build adapts AmericasLauncher by isaac-btw and contributors at 7236fbed9446901922f8b03e6028fd4d740ac0e7. See [source audit and limitations](docs/UPSTREAM_FEATURE_PARITY.md). Before redistribution resolve the upstream GPL-3.0-only project declaration versus GPL-2.0-only headers with the rights holders. Preserve notices, source and the matching license terms. The GeroMod6 banner comes from the owner's separate project. No game, driver, native mod or runner is bundled.

## Install on Windows

1. Check the ZIP against its separately obtained SHA-256 using Get-FileHash. The build is unsigned. Extract the **whole directory** to a new writable local folder. Run MelonLauncher.exe as a standard user. The full archive includes .NET. Lite requires the Windows x64 .NET 8 Desktop Runtime.
2. From Quick Play choose Start setup. Select English, Deutsch or Magyar, enter and save a local name, then locate your own legitimate unpacked installation containing game_scarlett_master.exe. You can skip setup and return via Settings. No game files or keys are downloaded.
3. In Versions choose Check releases, then a Windows FULL matching your hardware. Unsuffixed Windows FULL is the upstream NVIDIA release. UPDATE is offered for newer stable versions with a matching installed platform and eligible files. Otherwise use FULL. Only GitHub assets with SHA-256 metadata are accepted. You can also locate a trusted existing folder containing bin/larp.exe. External installations support play, configuration and mods but cannot be overwritten by the runner installer.
4. Play starts bin/larp.exe directly with the game executable, console selection and runner-local paths. Close the game before edits. The runner generates settings.ini after first use. Some driver components require separate setup documented by [LarpCity](https://github.com/larpcity/larp). Never install packages you don't trust.
5. The default root is %LOCALAPPDATA%/MelonLauncher. Create portable.flag beside the EXE before first start to use a MelonLauncher subfolder instead. Keep backups before changing versions. Archiving renames the managed installation and preserves its data. Do not remove the data root when replacing application binaries.

## Discord Rich Presence

This optional integration starts disabled. Open **Settings → Discord** in either layout. Create an application named MelonLauncher at the [Discord Developer Portal](https://discord.com/developers/applications), copy the public Application ID from General Information and select **Save and enable**. No bot or secret is required. Use the Discord desktop app with activity sharing enabled. The Discord application controls the displayed title and icon.

The launcher sends the public ID, its process ID, the localized launcher or game details, the active runner name during play and the session start time over local Discord IPC. When the runner launched by MelonLauncher exits, the activity returns to the launcher. Externally started games are not tracked. Reconnecting to Discord preserves the current timer. Disable the switch to stop sharing or use Clear to remove the ID from the active profile. A confirmed connection means Discord accepted the activity. Profile visibility also depends on Discord privacy settings.

## Files and trust

- The launcher writes config/launcher.json and config/launch-options.json. Advanced settings accept one NAME=value per line. Values are local plain text. Never store credentials there. Variables and extra arguments apply to the child only. Changing data paths may disconnect the launcher from game saves.
- Graphics choices come from settings.ini annotations, then upstream catalogs. Presets touch only existing supported keys. Default resets upscaler_mode, motion_blur and texture_detail to default. Quality, balanced and performance select the corresponding upscaler mode and turn off motion blur. Texture detail is full except performance lowers it by one level. A preview lists actual changes. Other settings are independent. Treat untested entries as experimental.
- Managed plugins use the runner's .melon-mods folder for ownership, disabled files and history. Only import trusted releases. Opening Mods requests the public Portwatch feeds. GitHub hosts the fallback catalog when both feeds fail. The gallery scenes are illustrations. Reports are community observations. Luau needs VISE and its Luau plugin. Direct ASI imports need an identifiable loader. External mods, including %LOCALAPPDATA%/larp/mods, can still load independently. Use Disable all mods for a clean run.
- For a verified GeroMod6 deployment put GeroMod6.zip and GeroMod6.zip.json next to the launcher. Only a trusted developer should provision the pin file. Fields are Version, Build (exact installed tag, space slash space, then Windows-Nvidia, Windows-AMD or Windows-Arc), GameVersion (1.0.2.1) and Sha256 (hex digest from an independent trusted channel). Only pin a tested compatible build. ZIP entries are GeroMod6.asi, ViceHook.dll from ViceHook 0.9.0, and GeroMod6Stuff/banner.png, optionally under GeroMod6/. A pre-existing shared DLL can block installation. The launcher leaves it intact. F12 is controlled by GeroMod6 itself.
- Local launcher update policy uses trusted-release.json beside the EXE with Version (three numeric parts), Sha256 and Notes. Obtain the pin independently of the ZIP. Verify and stage via Settings, then approve a side-by-side restart. Keep the previous EXE for rollback and change your shortcut manually. Portable mode uses manual replacement. There is no automatic upstream updater.
- Saves backs up the saves subtree only, not storage or photos. Ten slots rotate around locked backups. Restore retains the old folder with a before suffix. Use a separate full copy of data for disaster recovery. Check redacted logs before sharing.

## Reproduce

Use the .NET 8 SDK (tested 8.0.428). Run from the checkout root.

    dotnet restore MelonLauncher.sln
    dotnet build MelonLauncher.sln -c Release
    dotnet publish src/MelonLauncher -r win-x64 --self-contained true -c Release -o artifacts/win-x64

On Windows with the desktop SDK and an interactive desktop, close the launcher and run scripts/windows.ps1 for the test projects and startup smoke check. On Linux use scripts/test.sh and scripts/package.sh with Bash, file, zip, unzip and sha256sum. The WPF photo test can only compile there. Optional live integration downloads a real public release into a temporary directory, validates and installs it, tests an UPDATE and deletes the temporary installation without executing it.

    dotnet run --project tests/Library -- --live

The release ZIP contains the full self-contained directory. The source branch is development/melonlauncher-v0.1.3.

## Interface

Classic opens by default on first launch and the first upgrade from 0.1.1. Use the menu beside the logo to collapse the sidebar. Settings → General includes the language and Appearance controls. Switch to Modern for the thin sidebar and full gallery. Both layouts share the same library. Click Browse Portwatch mods for the gallery in Classic. Edit the UTF-8 files in `lang` and restart to apply text changes. Keep the keys intact. Built-in strings cover missing files. External content such as release notes, mod descriptions and technical diagnostics may remain in the source language. Version checks allow only newer 0.1.x builds of the launcher. LarpCity uses independent version numbers.

The additional AmericasLauncher reference for category placement was v3.2.0 (32cc91f372d90f0cdcfc77c76c955bc35cfb0d30). Barlow Condensed is distributed under the SIL OFL in OFL.txt. See Markdig-LICENSE.txt for the Markdown parser. The gallery artwork was generated for MelonLauncher.
