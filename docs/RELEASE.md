Windows 10/11 x64 fejlesztői előzetes, digitális aláírás nélkül.

**Ajánlott letöltés**

A `MelonLauncher-0.1.3-win-x64.zip` tartalmazza a futtatókörnyezetet. A kisebb `MelonLauncher-0.1.3-Lite-win-x64.zip` a Microsoft .NET 8 Desktop Runtime x64 telepítését igényli. Csomagold ki az egész ZIP-et egy új mappába, majd indítsd el a `MelonLauncher.exe` fájlt. Hordozható módban előbb mentsd el az adataidat.

### Discord Rich Presence

A Discord-aktivitás alapból ki van kapcsolva. A Klasszikus és a Modern nézetben is beállíthatod.

1. A [Discord Developer Portal](https://discord.com/developers/applications) oldalán válaszd a **New Application** lehetőséget. Az alkalmazás neve legyen **MelonLauncher**, mert ezt a nevet jeleníti meg a Discord.
2. A **General Information** lapon másold ki az **Application ID** számsort. Botot nem kell létrehozni. Tokent vagy titkos kulcsot ne adj meg.
3. A launcherben nyisd meg a **Beállítások → Discord** részt. Illeszd be a számsort, majd kattints a **Mentés és bekapcsolás** gombra.
4. Fusson az asztali Discord, és legyen engedélyezve az aktivitás megosztása. A beállítási panelen látod a kapcsolat állapotát.

Magyar felületen böngészéskor „A launcherben”, a MelonLauncherrel indított LarpCity futása alatt „Játékban · Grand Theft Auto VI” és „LarpCity” jelenik meg. A játék bezárásakor visszaáll a launcher állapota. Az eltelt idő a Discord újraindítása után is megmarad. A kapcsoló kikapcsolása vagy a launcher bezárása törli az aktivitást.

Az integráció helyi kapcsolaton működik. Játékfájlokat és külső modot nem igényel az aktivitás megjelenítéséhez. A ZIP-ek ellenőrzőösszegei a `SHA256SUMS.txt` fájlban találhatók.
