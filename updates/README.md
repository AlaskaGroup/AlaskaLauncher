# AlaskaLauncher kiadás és frissítés

A launcher ezt a beépített címet kérdezi le induláskor:

`https://github.com/AlaskaGroup/AlaskaLauncher/releases/latest/download/latest.json`

A GitHub Release-nek nyilvánosnak és stabilnak kell lennie (nem piszkozat, nem előzetes).
A launcher a `latest` release `latest.json` assetjét tölti le.

## Kiadás közzététele

1. Növeld a verziót a `Directory.Build.props` fájlban (például `0.2.8`).
2. Futtasd:

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File installer\build-installer.ps1 -Portable
   ```

3. Az `artifacts` mappában elkészül:
   - `AlaskaLauncher-<verzió>-win-x64-Setup.exe`
   - `AlaskaLauncher-<verzió>-win-x64-Portable.zip`
   - `latest.json`

   A `latest.json` alapból a `v<verzió>` tagre és a
   `https://github.com/AlaskaGroup/AlaskaLauncher` címre mutat. Más taghez add meg
   a `-ReleaseTag` paramétert.

4. A `AlaskaGroup/AlaskaLauncher` repóban hozz létre egy release-t a `v<verzió>` taggel.
   Töltsd fel a Setupot, a Portable ZIP-et és a `latest.json` fájlt, majd tedd közzé a release-t.
   A `latest.json` csak akkor válik elérhetővé a fenti címen, ha a release közzé van téve és
   tartalmazza ezt az assetet.

5. Ellenőrizd, hogy a fenti `latest.json` cím böngészőből elérhető.

A launcher ezután magától ellenőriz, letölti a Setupot, és ellenőrzi a méretét és SHA-256
hash-ét. Ha elkészült, az „Újraindítás és frissítés” gombbal azonnal telepíthető és a launcher
újraindul. Alapértelmezés szerint a letöltött frissítés a launcher következő bezárásakor
automatikusan települ, újraindítás nélkül; ez a Beállításokban kikapcsolható. A Setup admin
jogosultságot kér, ezért a Windows UAC ablaka megjelenik.

## Fejlesztéshez

Az `AlaskaLauncher.exe` mellé tett `update-source.txt` felülírja a beépített címet. Egy HTTPS
URL vagy egy helyi `latest.json` útvonal lehet benne. A `latest.example.json` a feed szerkezetét
mutatja. Éles kiadásnál nem kell ilyen fájlt a telepítőbe tenni.
