# AlaskaLauncher kiadás és frissítés

A launcher ezt a beépített címet kérdezi le induláskor:

`https://github.com/AlaskaGroup/AlaskaLauncher/releases/latest/download/latest.json`

A GitHub Release-nek nyilvánosnak és stabilnak kell lennie (nem piszkozat, nem előzetes).
A launcher a `latest` release `latest.json` assetjét tölti le.

## Kiadás közzététele

1. Növeld a verziót a `Directory.Build.props` fájlban a `0.3.x` verzióágon (például `0.3.1`).
2. Futtasd:

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File installer\build-installer.ps1
   ```

   A szkript az NSIS 3 fordítót használja, ha elérhető és elindul. Ha nem, az
   Inno Setup 6 fordítóval készít teljes telepítőt, a régebbi frissítőkkel
   kompatibilis `/S /D=...` indítóval. Az Inno ágat a `-Compiler Inno`
   paraméterrel lehet közvetlenül kiválasztani.

3. Az `artifacts` mappában elkészül:
   - `AlaskaLauncher-<verzió>-win-x64-Setup.exe`
   - `latest.json`

   A kiadás kizárólag ezt a két fájlt igényli; külön portable ZIP nem készül.

   A `latest.json` alapból a `v<verzió>` tagre és a
   `https://github.com/AlaskaGroup/AlaskaLauncher` címre mutat. Más taghez add meg
   a `-ReleaseTag` paramétert.

4. A `AlaskaGroup/AlaskaLauncher` repóban hozz létre egy release-t a `v<verzió>` taggel.
   Töltsd fel a Setupot és a `latest.json` fájlt, majd tedd közzé a release-t.
   A `latest.json` csak akkor válik elérhetővé a fenti címen, ha a release közzé van téve és
   tartalmazza ezt az assetet.

5. Ellenőrizd, hogy a fenti `latest.json` cím böngészőből elérhető.

A launcher indulásakor magától ellenőriz, letölti a Setupot, és ellenőrzi a méretét és SHA-256
hash-ét. Ha új verzió van, bezárja magát, telepíti a frissítést, majd elindítja az új launchert.
A Beállításokban a „Check on startup” kikapcsolható; a kézi ellenőrzés továbbra is elérhető.
A Setup admin jogosultságot kér, ezért a Windows UAC ablaka megjelenik.

## Fejlesztéshez

Az `AlaskaLauncher.exe` mellé tett `update-source.txt` felülírja a beépített címet. Egy HTTPS
URL vagy egy helyi `latest.json` útvonal lehet benne. A `latest.example.json` a feed szerkezetét
mutatja. Éles kiadásnál nem kell ilyen fájlt a telepítőbe tenni.
