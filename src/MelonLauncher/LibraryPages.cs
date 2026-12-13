using System.Text.RegularExpressions;
using System.Windows.Controls.Primitives;
namespace MelonLauncher;

public partial class MainWindow
{
    Release[] releases = [];
    string filter = "All";
    string progress = "";
    TextBlock liveProgress = new();
    CancellationTokenSource? transfer;
    readonly List<string> history = [];
    string GameExe => Path.Combine(p.Game, "game_scarlett_master.exe");
    bool GameOk => p.Game != "" && GameFinder.ExeIn(p.Game) == GameExe;
    void GamePath(string? path)
    {
        if (path == null) return;
        Edit();
        if (GameFinder.ExeIn(path) is not { } exe) throw new IOException(T("Choose the folder containing game_scarlett_master.exe", "A game_scarlett_master.exe mappáját válaszd ki."));
        Change(() => p.Game = Path.GetDirectoryName(exe)!);
    }
    void Locate()
    {
        Edit();
        if (Folder() is not { } path) return;
        if (!File.Exists(Path.Combine(path, "bin", "larp.exe"))) throw new IOException(T("Missing bin/larp.exe", "Hiányzik a bin/larp.exe"));
        RunnerPackage.RequireRealFolder(path);
        if (Ask(T("Trust this installation and its native plugins?", "Megbízol ebben a telepítésben és a bővítményeiben?")))
            Change(() => { p.Folder = path; var file = Path.Combine(path, "game-dir.txt"); if (File.Exists(file) && !GameOk) p.Game = File.ReadAllText(file).Trim(); });
    }
    string Hardware()
    {
        var gpus = new List<string>();
        using var display = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}");
        foreach (var key in display?.GetSubKeyNames().Where(x => int.TryParse(x, out _)) ?? [])
        {
            using var card = display!.OpenSubKey(key);
            if (card?.GetValue("DriverDesc") is string gpu)
                gpus.Add(gpu + (card.GetValue("HardwareInformation.qwMemorySize") is long v ? $"   {v / 1073741824d:F1} GB" : ""));
        }
        var cpu = Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString", "");
        return string.Join("   ·   ", gpus) + "\n" + cpu + "   ·   " + Environment.OSVersion.VersionString + "   ·   " + SystemParameters.PrimaryScreenWidth + " × " + SystemParameters.PrimaryScreenHeight + " DIP";
    }
    void AccountPage()
    {
        bool welcome = page == "Welcome";
        if (welcome) Add(Hero("MELON", T("Welcome  /  Set up your local library", "Üdvözlünk  /  Helyi könyvtár beállítása")));
        var name = new TextBox { Text = p.Name, Width = 210, MaxLength = 24 };
        void Apply(bool done)
        {
            if (!Regex.IsMatch(name.Text.Trim(), @"^[\p{L}\p{N} _.-]{1,24}$")) throw new ArgumentException(T("Enter a valid player name.", "Adj meg érvényes játékosnevet."));
            p.Name = name.Text.Trim(); p.Ready |= done; Save(); Go(done ? "Home" : page);
        }
        Add(Card(Label(T("Local profile", "Helyi profil")), Row(name, Btn(T("Save", "Mentés"), () => Apply(false), true),
            Btn("English", () => Change(() => p.Hungarian = false), !p.Hungarian), Btn("Magyar", () => Change(() => p.Hungarian = true), p.Hungarian))),
            Card(Label(T("Game installation", "Játék helye")), Txt(GameOk ? p.Game : T("Select your own unpacked game.", "Válaszd ki a saját kicsomagolt játékodat.")),
            Row(Btn(T("Browse folder", "Mappa"), () => GamePath(Folder())), Btn("game_scarlett_master.exe", () => GamePath(Path.GetDirectoryName(Pick("Game|game_scarlett_master.exe")))))),
            Card(Label(T("Hardware", "Hardver")), Txt(Hardware())), Card(Label("LarpCity"), Txt(Installed ? Runner : T("Not installed", "Nincs telepítve")),
            Row(Btn(T("Locate", "Megkeresés"), Locate), Btn(T("Versions", "Verziók"), () => Go("Versions")))));
        Add(Btn(T("Find games automatically", "Játékok automatikus keresése"), () => TaskRun("Game Finder", async token =>
            found = await Task.Run(() => GameFinder.Search(InstallFinder.DefaultRoots(), token).ToArray(), token))));
        foreach (var game in found) Add(Btn(game, () => GamePath(Path.GetDirectoryName(game))));
        if (welcome) { Add(Btn(T("Continue to Home", "Tovább a kezdőlapra"), () => Apply(true), true)); return; }
        LaunchEditor();
        Updates();
        var intervals = Row(Label(T("Automatic backup interval", "Automatikus mentések időköze")));
        foreach (var min in new[] { 5, 10, 15, 30, 60 }) intervals.Children.Add(Btn(min + " min", () => Change(() => p.Minutes = min), p.Minutes == min));
        Add(intervals);
        var options = Row(Btn("Modern", () => Change(() => p.Classic = false), !p.Classic), Btn(T("Classic", "Klasszikus"), () => Change(() => p.Classic = true), p.Classic));
        foreach (double scale in new[] { .5, .65, .75, .9, 1 }) options.Children.Add(Btn(scale.ToString("P0"), () => Change(() => p.Scale = scale), p.Scale == scale));
        Add(Card(Label(T("Appearance", "Megjelenés")), options), Card(Label(T("Launch options", "Indítási beállítások")),
            Row(Btn(T("Disable all mods", "Összes mod tiltása"), () => Change(() => p.Safe = !p.Safe), p.Safe),
            Btn("HDR", () => Change(() => p.Hdr = !p.Hdr), p.Hdr), Btn(T("Automatic backups", "Automatikus mentés"), () => Change(() => p.AutoSave = !p.AutoSave), p.AutoSave))),
            Card(Label("MelonLauncher   /   0.1.0"), Txt(Root), Txt("Windows x64   ·   .NET 8   ·   WPF   /   AmericasLauncher · isaac-btw & contributors · 7236fbed",13,"Soft"),
            Row(Btn("GitHub", () => Open("https://github.com/samudinnye/MelonLauncher")), Btn(T("Data folder", "Adatmappa"), () => Open(Root)), Btn(T("Setup", "Első lépések"), () => Go("Welcome")))));
    }
    void Home()
    {
        var play = Btn(playing ? T("RUNNING", "FUT") : !Installed ? T("INSTALL", "TELEPÍTÉS") : !GameOk ? T("SET UP", "BEÁLLÍTÁS") : T("▶   PLAY", "▶   JÁTÉK"),
            () => { if (!Installed) Go("Versions"); else if (!GameOk) Go("Settings"); else Play(); }, true);
        play.Padding = new(42, 13, 42, 13); play.FontSize = 22; play.Margin = new(0, 8, 0, 8); play.IsEnabled = !playing;
        Add(Hero("LARPCITY", Installed ? T("Installed   /   ", "Telepítve   /   ") + Build : T("Choose a Windows build to get started.", "Válassz Windows-verziót a kezdéshez."), play),
            Label(T("Quick access", "Gyorselérés")));
        UniformGrid tiles = new() { Columns = 5 };
        foreach (var (id, icon, label, desc) in new[]{
            ("Game","\uE9E9",T("Settings","Beállítások"),T("Graphics & display","Grafika és kijelző")),
            ("Keys","\uE765",T("Controls","Irányítás"),T("Keys & mouse","Billentyűzet és egér")),
            ("Saves","\uE74E",T("Saves","Mentések"),T("Backup history","Biztonsági másolatok")),
            ("Tools","\uE9D9",T("Performance","Teljesítmény"),"PresentMon"),
            ("Mods","\uE74C",T("Mods","Modok"),"GeroMod6")})
        {
            var b = Btn("", () => Go(id)); var glyph = Txt(icon, 26, "Mint"); glyph.FontFamily = new("Segoe MDL2 Assets");
            b.Background = B("Card"); b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Content = Stack(glyph, Txt(label, 18, "Ink", true), Txt(desc, 13, "Soft"));
            tiles.Children.Add(b);
        }
        Add(tiles, Card(Label(T("Activity", "Aktivitás")), Txt($"{TimeSpan.FromSeconds(p.Seconds).TotalHours:F1} h     /     {p.Last?.ToLocalTime().ToString("g") ?? "—"}", 21),
            Txt(T("Recorded session time   /   Last launch", "Mért játékidő   /   Utolsó indítás"), 13, "Soft")));
    }
    async void Play()
    {
        try
        {
            Edit(); RequireRunner();
            if (!GameOk) throw new IOException(GameExe);
            var menu = Path.Combine(Data, "menu_style.ini");
            var console = Read(menu).LastOrDefault(r => r.Key == "console")?.Value == "series-s" ? "series-s" : "series-x";
            var start = new ProcessStartInfo(Exe) { UseShellExecute = false, WorkingDirectory = Runner };
            if (!p.Safe && ModsStore.List().Any(m => m.BuiltIn && m.Enabled && (m.Build != Build || !Compatible(Trusted()))))
                throw new IOException(T("GeroMod6 compatibility changed. Disable it or launch without mods.", "Megváltozott a GeroMod6 kompatibilitása. Tiltsd le, vagy indítsd modok nélkül."));
            Configure(start, console);
            using var process = Process.Start(start) ?? throw new IOException(Exe);
            playing = true; var timer = Stopwatch.StartNew(); p.Last = DateTime.UtcNow; Go(page);
            await MonitorSession(process); p.Seconds += (long)timer.Elapsed.TotalSeconds; Save();
            Notice($"LarpCity   /   {process.ExitCode}");
            if (p.AutoSave && Directory.Exists(Saves)) await Task.Run(() => Backup(false));
        }
        catch (Exception ex) { Error(ex); }
        finally { playing = false; Go(page); }
    }

    async void TaskRun(string title, Func<CancellationToken, Task> run, bool duringPlay = false)
    {
        try
        {
            if (!duringPlay) Edit(); else if (busy) return;
        }
        catch (Exception ex) { Error(ex); return; }
        busy = true; transfer = new(); progress = title; Activity.Text = title; Notice(title);
        try { await run(transfer.Token); progress = title + "   ✓"; }
        catch (OperationCanceledException) { progress = title + "   ×"; }
        catch (Exception ex) { progress = title + "   /   " + ex.Message; Error(ex); }
        finally
        {
            history.Insert(0, DateTime.Now.ToString("t") + "    " + progress);
            transfer.Dispose(); transfer = null; Activity.Text = ""; busy = false; Notice(progress); Go(page);
        }
    }
    void Downloads()
    {
        if (busy) { liveProgress = Txt(progress); Add(Card(liveProgress, Btn(T("Cancel download", "Letöltés megszakítása"), () => transfer?.Cancel()))); }
        foreach (var h in history) Add(Card(Txt(h)));
        if (history.Count > 0) Add(Btn(T("Clear history", "Előzmények törlése"), () => { history.Clear(); Go(page); }));
        if (Directory.Exists(Path.Combine(Root, "downloads"))) Add(Btn(T("Downloads folder", "Letöltési mappa"), () => Open(Path.Combine(Root, "downloads"))));
        if (!busy && history.Count == 0) Add(Card(Txt(T("No tasks this session.", "Ebben a munkamenetben még nincs feladat."))));
    }
    void Install(Release r, Asset full, bool update)
    {
        Edit();
        if (p.Folder != "") throw new IOException(T("External installation is read-only for runner updates.", "Külső telepítés nem frissíthető innen."));
        var a = r.Select(full, Runner, update);
        if (!Ask($"{a.name}   /   {a.size / 1048576d:N1} MB\n{Runner}\n" + T("Install this native release from larpcity/larp?", "Telepíted ezt a larpcity/larp kiadást?"))) return;
        var elapsed = Stopwatch.StartNew();
        var report = new Progress<long>(n =>
        {
            if (busy)
            {
                double speed = n / Math.Max(.1, elapsed.Elapsed.TotalSeconds);
                progress = $"{a.name}    {n * 100 / a.size}%    {n / 1048576d:N1} / {a.size / 1048576d:N1} MB    {speed / 1048576d:N1} MB/s    {(a.size - n) / speed:F0} s";
                liveProgress.Text = progress; Notice(progress); Activity.Text = $"↓ {n * 100 / a.size}%";
            }
        });
        TaskRun(r.tag_name, async token =>
        {
            var gero = ModsStore.List().FirstOrDefault(m => m.BuiltIn && m.Enabled);
            if (gero != null && (r.tag_name != VersionTag || !LarpCityBuild.CanUpdate(Runner, full.Platform!)))
            {
                if (!Ask(T("Disable GeroMod6 before changing builds?", "Letiltod a GeroMod6-ot a verzióváltás előtt?"))) throw new OperationCanceledException();
                ModsStore.Toggle(gero, Build);
            }
            try
            {
                await Library.Install(a, r.tag_name, Runner, Path.Combine(Root, "downloads"), Idle, report, token);
            }
            catch
            {
                if (gero != null && gero.Build == Build && ModsStore.List().FirstOrDefault(m => m.BuiltIn) is {Enabled:false} disabled)
                    ModsStore.Toggle(disabled,Build);
                throw;
            }
            TryBundle(false);
        });
    }
    void Versions()
    {
        var tabs = Row();
        foreach (var (key, name) in new[] { ("All", T("All versions", "Minden verzió")), ("Installed", T("Installed", "Telepítve")), ("Updates", T("Updates", "Frissítések")), ("Favorites", T("Favorites", "Kedvencek")) })
            tabs.Children.Add(Btn(name, () => { filter = key; Go(page); }, filter == key));
        Add(tabs, Row(Btn(T("Check releases", "Kiadások keresése"), () => TaskRun("GitHub", async token => releases = await Library.Releases(token)), true),
            Btn(T("Locate", "Megkeresés"), Locate), Btn("GitHub ↗", () => Open("https://github.com/larpcity/larp/releases")),
            Btn("★ LarpCity", () => Change(() => p.Favorite = !p.Favorite), p.Favorite)));
        if (filter == "All") Add(Card(Txt("VODKA     /     " + T("Coming soon", "Hamarosan"), 18, "Mute", true)));
        if (filter == "Favorites" && !p.Favorite || filter == "Installed" && !Installed) return;
        if (Installed) Add(Card(Label("LarpCity    " + Build), Txt(Runner), Row(Btn(T("Open folder", "Mappa"), () => Open(Runner)),
            Btn(T("Pin", "Rögzítés"), () => Change(() => p.Pin = !p.Pin), p.Pin), Btn(p.Folder != "" ? T("Forget", "Leválasztás") : T("Archive installation", "Telepítés archiválása"), () =>
            {
                Edit(); if (!Ask(Runner + "\n" + T("Keep all files and detach?", "Leválasztás a fájlok megőrzésével?"))) return;
                if (p.Folder == "") Directory.Move(Runner, Runner + ".archive-" + Guid.NewGuid());
                Change(() => p.Folder = "");
            }))));
        if (filter == "Installed") return;
        if (releases.Length == 0) Add(Card(Txt(T("Check releases to load available Windows packages.", "A Windows-csomagokhoz keresd meg a kiadásokat."))));
        foreach (var r in releases)
        {
            var builds = r.assets.Where(a => a.Platform != null).ToArray();
            if (builds.Length == 0) continue;
            var actions = Row();
            foreach (var a in builds)
            {
                bool update = Installed && LarpCityBuild.CanUpdate(Runner, a.Platform!) &&
                    Version.TryParse(VersionTag.TrimStart('v'), out var old) && Version.TryParse(r.tag_name.TrimStart('v'), out var latest) && latest > old;
                if (filter == "Updates" && !update) continue;
                if (update) actions.Children.Add(Btn(T("Update", "Frissítés") + " " + a.Platform, () => Install(r, a, true), true));
                actions.Children.Add(Btn($"{a.Platform}   FULL   {a.size / 1048576d:F0} MB", () => Install(r, a, false)));
            }
            if (actions.Children.Count > 0) Add(Card(Label($"LarpCity    {r.tag_name}    /    {r.published_at:d}    {(r.prerelease ? "PRE" : "")}"),
                actions, new Expander { Foreground = B("Soft"), Header = T("Release notes", "Kiadási jegyzetek"), Content = Txt(r.body ?? "—") }));
        }
    }
}
