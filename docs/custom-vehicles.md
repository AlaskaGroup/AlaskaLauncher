# GeroMod6 custom vehicles

Open **Vehicles → Custom Vehicles**. The Patriot (Hummer) Limo (`patriot`), BF Ramp Buggy (`dune4`) and Ice Cream Van (`icedcreamvan`) start in preview mode. The ice cream van previews are rendered from the converted GLB. The Ramp Buggy ZIP contains only GTA V textures.

Each custom vehicle has two preview cards on the same pale lavender studio backdrop: the main studio view and a head-on front view. Press **Left / Right** in Custom Vehicles to switch between them; **FRONT VIEW** marks the alternate picture. The other vehicle categories keep their single catalog image. The front views are illustrations, not captures from the game.

The main cards are `card_517dd754f2d40ee6db60.png` and `card_2c437d8988d2a2f2edf8.png`; their front views are `card_ea6d2e23a44b338969fb.png` and `card_030be5c8a44ad5ab5c96.png`.

The current ViceHook SDK spawns models already registered in the game. It cannot import GTA V model files. A compatible vehicle package must register its model separately before this menu can spawn it.

When the menu opens, GeroMod6 reads the Vehicle Forge index at `%LOCALAPPDATA%/VehicleForge/addons.tsv`. It matches the exact IDs below, optionally prefixed with `gero_`. The index supplies keys only. The port still needs a compatible runtime adapter that loads the native packages at startup. Restart the game after installing a package.

The launcher bundles `GeroMod6-VehicleForge-Local.zip` and installs its editable Vehicle Forge source projects into `%LOCALAPPDATA%\VehicleForge\Projects\GeroMod6-VehicleForge-Local` on startup and before a mod-enabled launch. When a newer launcher carries a changed archive, the installed copy is replaced automatically; files outside that folder are untouched. The `patriot` and `icedcreamvan` folders each contain a `.vehicle` project and its GLB. These are source projects, not compiled game packages. The Mods page's Custom vehicles button opens their location and reports how many source projects and native model keys are present. The in-game menu shows whether the source is missing or still needs a native build. A key in `addons.tsv` alone does not establish that the current runner registered the model.

A self-contained launcher install would need to ship a verified, locally built Vehicle Forge compiler and compatible Vise Forge startup adapter, prepare the required references from each player's authorized matching GameData, compile and register the two source models, and start with the correct paired runtime. The current launcher only ships the source projects. Stock Vodka does not implement the required startup ABI, and LARP City support is experimental; do not mark the vehicles spawnable by copying the example hashes. The upstream [build guide](https://github.com/zexrox/vehicle-forge/blob/main/docs/BUILD.md) and [compatibility notes](https://github.com/zexrox/vehicle-forge/blob/main/docs/RELEASE.md) describe the prerequisites. Generated title-derived data should remain local.

For manual overrides, create `GeroMod6Stuff/custom-vehicles.ini` beside the mod's banner in the active port. Fill in only the entries for registered vehicles using the package's 16-digit hexadecimal game model keys. Leave unknown keys blank. GTA V spawn names and 32-bit hashes cannot be used as keys.

```ini
[Vehicles]
patriot=
dune4=
icedcreamvan=
```

Reopen Custom Vehicles to reload the file. The menu checks the key format. The game decides whether it can spawn the model when you press Enter. Spawn attempts use the standard ground placement and cooldown.
