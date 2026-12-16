# Frissítések saját tárhelyről

A forráskód privát maradhat. A felhasználóknak a telepítőt és egy kis JSON-fájlt kell elérniük.

1. Töltsd fel az `artifacts/AlaskaLauncher-0.1.18-win-x64-Setup.exe` telepítőt a saját HTTPS-tárhelyedre.
2. Másold a `latest.example.json` mintát `latest.json` néven. Az `Url` értéke a telepítő vagy a letöltési oldal teljes HTTPS-címe legyen. A `Version` mezőbe az adott kiadás száma kerül, például `0.1.18`.
3. Töltsd fel a `latest.json` fájlt állandó HTTPS-címre. A cím közvetlenül a JSON-t adja vissza, átirányítás és bejelentkezés nélkül.
4. A már telepített példányban tedd a JSON teljes HTTPS-címét egyetlen sorban az `AlaskaLauncher.exe` melletti `update-source.txt` fájlba. Ne írj bele jelszót vagy tokent. Indítsd újra a launchert.

Ha a címet minden új telepítésbe be szeretnéd építeni, tedd ugyanezt a fájlt a `src/AlaskaLauncher` mappába, majd futtasd a projekt gyökeréből a `pwsh installer/build-installer.ps1` parancsot. A kész telepítőt töltsd fel. A mostani csomag még nem tartalmaz címet.

Új kiadásnál előbb az új telepítőt töltsd fel, majd cseréld a JSON-ban a verziót és a linket. A launcher csak újabb 0.1.x verziót jelez. A gomb a böngészőben nyitja meg a linket. A telepítés kézi.

Online cím nélkül a Beállítások frissítési részén a **Helyi JSON ellenőrzése** gombbal próbálhatod ki a mintát. Azonos verziónál nincs frissítés. Ha a másolatban 0.1.19-re írod át a verziót, megjelenik az értesítés. A mintában szereplő example.com cím csak helykitöltő.
