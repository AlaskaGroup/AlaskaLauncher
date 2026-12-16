# LarpCity saját tárhelyen

A kliens az alkalmazás mellé csomagolt `larpcity.json` fájlból olvassa a közvetlen HTTPS-linkeket és az elvárt SHA-256 értékeket. A privát GitHub-tárolóhoz nincs szükség hozzáférésre.

1. Töltsd fel a változatlan FULL ZIP-et a saját tárhelyedre. A link bejelentkezés nélkül közvetlenül a ZIP-et adja vissza. Jelszó, személyes token és lejáró link ne kerüljön a kliensbe.
2. A projekt gyökeréből futtasd az alábbi parancsot a saját fájloddal, verzióddal és linkeddel. Az itt szereplő cím csak példa.

```powershell
pwsh -File scripts/set-larp-package.ps1 -Zip 'C:\Downloads\larp-v1.3.1-windows-FULL.zip' -Version 1.3.1 -Url 'https://example.com/larp-v1.3.1-windows-FULL.zip'
```

3. A szkript a BUILD.txt alapján azonosítja a GPU-t, majd a fájlméretet és az ellenőrzőösszeget is beírja a `src/AlaskaLauncher/larpcity.json` fájlba. GPU-nként külön futtasd a megfelelő FULL ZIP-pel. Az azonos GPU korábbi bejegyzése frissül.
4. A `pwsh -File installer/build-installer.ps1` újracsomagolja a klienst a beállításokkal. Új csomag kiadásakor az új linket és a hozzá tartozó ellenőrzőösszeget együtt kell terjeszteni.

Ahol nincs beállított link, a Telepítés gomb helyi ZIP-et kér. A fájlban egy BUILD.txt és mellette egy bin/larp.exe szükséges. A helyi ellenőrzőösszeg a kiválasztás utáni változást érzékeli. Csak megbízható eredetű csomagot válassz. A már kicsomagolt példány a hárompontos menüben is megadható.
