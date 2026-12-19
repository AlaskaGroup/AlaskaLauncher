# AlaskaLauncher changelog

## v0.3.0 – 2026-12-19

A 0.3.x kiadási vonal első verziója. Az ezt követő kiadások 0.3.1, 0.3.2, … formában folytatódnak; a build csak 0.3.x verziószámot engedélyez. Ez az összefoglaló a 0.2.0 óta elkészült frissítéseket is tartalmazza.

### Felbontás és portváltás

- A **Game settings → Resolution** beállítás most már induláskor tényleg érvényesül. A VODKA a `LARP_RESOLUTION` környezeti változón keresztül kapja a felbontást (a `settings.ini`-ben lévő `resolution` sort figyelmen kívül hagyja).
- A **2560x1080** és a VODKA saját listáján kívüli egyéb méretek a beépített VI-Ultrawide patcheket használják: a launcher az `ultrawide/uw-options.ini` `res_x`/`res_y` értékét állítja, a felhasználó többi ultrawide beállítását megtartva.
- A jobb alsó **közös portválasztó** most már az aktív indítási portot is átállítja, és a mentett kijelölés induláskor átkerül az aktív portba. Így nem fordulhat elő, hogy a Vodka beállításait módosítod, de a **Play** a LarpCityt indítja.

### GeroMod6 6.4.10

- **Időjárás:** a Clear skies, Sunny, Overcast, Fog, Rain, Thunderstorm és Hurricane a ViceHook által tesztelt `SET_WEATHER_TYPE` flag-ekkel azonnal érvényesül; a Reset weather a `CLEAR_WEATHER_TYPE_PERSIST` paranccsal visszaadja a normál időjárást.
- **Kedvencek:** a Tab-bal megjelölt kedvencek a `%LOCALAPPDATA%\GeroMod6\settings.ini` `[Favourites]` / `Keys` értékébe mentődnek, és a mod következő indulásakor visszatöltődnek.
- **Infinite ammo:** a hagyományos lőszerek mellett a gránátok, a dobható fegyverek, a rakétavető/Launcher fegyverek és a Proximity Mine is végtelen.
- **Ruhapreview:** kizárólag kép (kategória-illusztráció vagy opcionális egyedi `Wardrobe/<típus>_<azonosító>.png`), nem 3D karakter.
- **Custom járművek:** a kártyákon alapnézet és elölnézet (FRONT VIEW) is van; a Patriot Limo, a BF Ramp Buggy és az Ice Cream Van a saját előnézetét mutatja.

### Modok

- Minden natív mod **kizárólag a kiválasztott port `mods` mappájába** települ. A `mods/`, `plugins/`, `bin/plugins/`, `bin/scripts/` csomagszerkezeteket a launcher leképezi a port `mods` mappájába; a Luau szkriptek a `mods/scripts` alá kerülnek.
- A hamis *„This package needs a custom setup…”* hiba megszűnt. A README, LICENSE, telepítő fájlok és egyéb nem a modhoz tartozó fájlok kimaradnak ahelyett, hogy elutasítanák a csomagot.
- A több ezer képet tartalmazó (pl. Vice Living) és egyéb nagyobb csomagok is telepíthetők; a megerősítő ablak nagy csomagnál már csak az első fájlokat és a darabszámot mutatja.
- Ha egy release több komponenst tartalmaz, a launcher a fő mod archívumot választja (pl. Vice Livingnél a `ViceLiving.zip`-et), nem az elsőként listázott mellékkomponenst.
- Modfrissítési ajánlat csak akkor jelenik meg, ha tényleg újabb verzió érhető el; a telepített állapot és az elérhető frissítés a kártyákon is látszik.

### GeroMod6 Vehicle Forge Local

- A launcher mostantól magával szállítja a `GeroMod6-VehicleForge-Local.zip` forrásprojektjeit, és induláskor automatikusan telepíti, illetve változás esetén frissíti őket ide: `%LOCALAPPDATA%\VehicleForge\Projects\GeroMod6-VehicleForge-Local`.
- A hiányzó fájlokat a launcher pótolja, a csomagon kívüli felhasználói fájlokhoz nem nyúl. A csomag a `patriot` és az `icedcreamvan` Vehicle Forge Studio projekteket (`.vehicle` + `.glb`) tartalmazza.
- Ezek forrásprojektek, nem lefordított játékcsomagok: a natív jármű modellhez a Vehicle Forge Studio-ban kell a fordítást elvégezni.

### Egyéb változások a 0.2.0 óta

- A **Menyoo DX12** és a **4PlayersCoop** automatikusan települ a Modok oldalról.
- A GeroMod6 a VODKA-nál a ViceHook in-frame overlayét használja; a vodkai `ViceHook.ini` `[overlay] in_frame=1` alapértéket kap.
- A **Skip game intro** és a **Skip launcher splash screens** beállításokkal az intro és a launcher splash képernyők átugorhatók.
- A játékablak saját ikont és `AlaskaLauncher` feliratot kap; a játékverzió-felismerés PE-azonosítót és `MicrosoftGame.Config`-ot is olvas.
- A megosztott, megjegyzett portválasztó a Mods, Saves, Game settings és Game settings → Controls oldalakon egységes.
- Launcherfrissítés: a Setup letöltése, méret- és SHA-256-ellenőrzés, majd automatikus telepítés és újraindítás.

## v0.2.0

- Új portok: Vodka és VIctory Bogdy.
- A Vodka a szükséges runtime-okat automatikusan telepíti.
- Átdolgozott Home, verziókezelő, Mods, Saves és Discord Rich Presence.
- Lekerekített, fix méretű ablak és kimeneti konzol a Versions oldalon.
- Launcherfrissítések, setup varázsló és NVIDIA shader heap javítás.

## v0.1.0

- Első fejlesztői verzió: LarpCity library, játékbeállítások, irányítás, helyi modok és forgó mentésmentések.
