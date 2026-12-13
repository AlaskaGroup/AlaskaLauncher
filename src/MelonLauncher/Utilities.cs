using System.Windows.Media.Imaging;
using System.Security.Cryptography;

namespace MelonLauncher;

public partial class MainWindow
{
    readonly PortwatchClient catalog = new();
    PortwatchCatalog? feed;
    ModLibrary ModsStore => new(Runner, Idle);
    static string BundleFile => Path.Combine(AppContext.BaseDirectory, "GeroMod6.zip");
    static Bundle? Trusted() => File.Exists(BundleFile) && File.Exists(BundleFile + ".json") ?
        JsonSerializer.Deserialize<Bundle>(File.ReadAllText(BundleFile + ".json")) : null;
    bool Compatible(Bundle? b) => Installed && VersionTag != "" && LarpCityBuild.InstalledPlatform(Runner) != null &&
        b != null && b.Build == Build && b.GameVersion == "1.0.2.1" && GameOk &&
        FileVersionInfo.GetVersionInfo(GameExe).FileVersion?.Replace(", ", ".") == b.GameVersion;
    void TryBundle(bool manual)
    {
        var b = Trusted();
        if (Compatible(b)) ModsStore.Install(BundleFile, b!.Version, b, Build);
        else if (manual) throw new IOException(T("No compatible bundle.", "Nincs kompatibilis csomag."));
    }
    bool PreviewMod(string paths) => Dispatcher.Invoke(() => Ask(T("Install these files?", "Telepíted ezeket a fájlokat?") + "\n" + paths));
    void Profiles(List<Plugin> mods)
    {
        var path = Path.Combine(Runner, ".melon-mods", "profiles.json");
        var profiles = File.Exists(path) ? JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, bool>>>(File.ReadAllText(path)) ?? new() : new();
        var box = new TextBox { MaxLength = 32, Width = 170 };
        var row = Row(box, Btn(T("Save profile", "Profil mentése"), () =>
        {
            Edit();
            var name = box.Text.Trim();
            if (name == "" || profiles.ContainsKey(name) && !Ask(name + " ?")) return;
            RunnerPackage.RequireRealFolder(Path.GetDirectoryName(path)!);
            profiles[name] = mods.ToDictionary(m => m.Id, m => m.Enabled);
            Preferences.Write(path, profiles); Go(page);
        }));
        foreach (var pair in profiles) row.Children.Add(Btn(pair.Key, () =>
        {
            Edit();
            if (pair.Value.GetValueOrDefault("GeroMod6") && !Compatible(Trusted())) throw new IOException("GeroMod6 / 1.0.2.1");
            ModsStore.Profile(pair.Value, Build); Go(page);
        }));
        Add(Card(Label(T("Mod profiles", "Modprofilok")), row));
    }
    void Import(string? replace = null)
    {
        RequireRunner(); Edit();
        if (Pick("Mod|*.zip;*.dll;*.asi;*.luau") is not { } file) return;
        if (!Ask(T("Native mods can run code. Trust this package?", "A natív modok kódot futtathatnak. Megbízol ebben a csomagban?") + "\n" + file)) return;
        TaskRun(Path.GetFileName(file), token => Task.Run(() => ModsStore.Install(file, "Local", replace: replace, preview: PreviewMod), token));
    }
    void Mods()
    {
        var store = ModsStore;
        var list = Installed ? store.List() : [];
        var builtin = list.FirstOrDefault(x => x.BuiltIn);
        var banner = new Image { Source = new BitmapImage(new Uri("pack://application:,,,/Assets/gero.png")), Width = 252, Height = 84, Stretch = Stretch.UniformToFill, Margin = new(0, 0, 20, 0) };
        var info = Stack(Label(T("Built-in   /   Official MelonLauncher mod", "Beépített   /   Hivatalos MelonLauncher mod")),
            Txt("GeroMod6     ·     F12", 22, "Ink", true), Txt("ViceHook 0.9.0   /   1.0.2.1", 13, "Soft"));
        Add(Card(Row(banner, info)));
        void InstalledCard(Plugin mod)
        {
            var buttons = Row(Btn(mod.Enabled ? T("Disable", "Letiltás") : T("Enable", "Engedélyezés"), () =>
            {
                Edit(); if (mod.BuiltIn && !mod.Enabled && !Compatible(Trusted())) throw new IOException("GeroMod6 / 1.0.2.1");
                store.Toggle(mod, Build); Go(page);
            }));
            if (!mod.BuiltIn)
            {
                buttons.Children.Add(Btn(T("Update from file", "Frissítés fájlból"), () => Import(mod.Id)));
                buttons.Children.Add(Btn(T("Uninstall", "Eltávolítás"), () => { Edit(); if (Ask(T("Remove ", "Eltávolítás: ") + mod.Id + "?")) { store.Remove(mod); Go(page); } }));
            }
            Add(Card(Txt(mod.Id + "   /   " + mod.Version, 17, "Ink", true), Txt(string.Join("   ·   ", mod.Files.Keys), 13, "Soft"),
                Row(Label(mod.Enabled ? T("Enabled", "Engedélyezve") : T("Disabled", "Letiltva")), buttons)));
        }
        if (builtin != null) InstalledCard(builtin);
        if (Compatible(Trusted())) Add(Btn((builtin == null ? T("Install", "Telepítés") : T("Repair / update", "Javítás / frissítés")) + " GeroMod6   " + Trusted()?.Version,
            () => TaskRun("GeroMod6", token => Task.Run(() => TryBundle(true), token)), true));
        else Add(Txt(T("No verified compatible GeroMod6 bundle available.", "Nincs ellenőrzött, kompatibilis GeroMod6-csomag."), 14, "Warn"));
        if (p.Safe) Add(Txt("LARP_NO_MODS = 1", 15, "Warn"));
        if (Installed)
        {
            Add(Row(Btn(T("Import mod", "Mod importálása"), () => Import(), true), Btn(T("Open mods", "Modok mappája"), () =>
            {
                var path = Path.Combine(Runner, "mods"); Directory.CreateDirectory(path); Open(path);
            })));
            Profiles(list);
            foreach (var mod in list.Where(m => !m.BuiltIn)) InstalledCard(mod);
        }
        var search = new TextBox { Width = 200, ToolTip = T("Search", "Keresés") };
        Add(Row(Label("Portwatch"), search, Btn(T("Load catalog", "Katalógus betöltése"), () => TaskRun("Portwatch", async token => feed = await catalog.FetchAsync(token)))));
        if (feed == null) return;
        var results = Stack(); Add(results);
        void Filter()
        {
            results.Children.Clear();
            foreach (var m in feed.Mods.Where(m => m.Category != "launchers" && m.Matches(search.Text, null, null)))
            {
                var actions = Row(Btn("Portwatch ↗", () => Open(m.ProjectUrl)));
                if (m.CanCheckRelease && Installed) actions.Children.Add(Btn(T("Check releases", "Kiadások keresése"), () => FetchMod(m)));
                results.Children.Add(Card(Label(m.Category + "   /   " + m.Author), Txt(m.Name + "  " + m.Version, 19, "Ink", true), Txt(m.Description, 14, "Soft"),
                    Txt(string.Join("    ", m.Reports.Select(r => r.Label)), 13, "Info"), actions));
            }
        }
        search.TextChanged += (_, _) => Filter(); Filter();
    }
    void FetchMod(PortwatchMod m) => TaskRun(m.Name, async token =>
    {
        var assets = await catalog.ReleasesAsync(m, token);
        var a = assets.FirstOrDefault(x => Path.GetExtension(x.Name).ToLowerInvariant() is ".zip" or ".dll" or ".asi" or ".luau");
        if (a == null || Path.GetFileName(a.Name) != a.Name || a.Name.Contains(':')) throw new IOException(T("No supported asset.", "Nincs támogatott csomag."));
        if (!Ask($"{m.Repo}   /   {a.Tag}\n{a.Label}\n" + T("Native code. Confirm compatibility and trust before installation.", "Natív kód. Ellenőrizd a kompatibilitást és a forrást telepítés előtt."))) throw new OperationCanceledException();
        using var download = await catalog.DownloadAsync(a, null, token);
        var dest = Path.Combine(Directory.CreateDirectory(Path.Combine(Root, "downloads", Guid.NewGuid().ToString("N"))).FullName, a.Name);
        download.Position = 0;
        await using (var file = File.Create(dest)) await download.CopyToAsync(file, token);
        await Task.Run(() => ModsStore.Install(dest, a.Tag, replace: m.Repo, preview: PreviewMod), token);
    });

    readonly SaveBackupStore backups = new(Path.Combine(Root, "backups", "saves"));
    void Backup(bool manual)
    {
        var scan = SaveScanner.Scan(Saves);
        if (!scan.HasSaves) throw new IOException(T("No recognized slots.", "Nincs felismert mentés."));
        if (backups.Create(Saves, "LarpCity", SaveScanner.ContentHash(Saves), scan, manual).Outcome == SaveBackupStore.Outcome.AllLocked)
            throw new IOException(T("Unlock a backup first.", "Oldd fel egy másolat zárolását."));
    }
    void Restore(string file)
    {
        RequireRunner(); Edit();
        if (Ask(T("Replace saves? Previous folder will be kept.", "Visszaállítod a mentéseket? A régi mappa megmarad.")))
            TaskRun("ZIP", token => Task.Run(() => Library.Restore(file, Saves), token));
    }
    void SavePage()
    {
        var bar = Row(Btn(T("Refresh", "Frissítés"), () => Go(page)), Btn(T("Import", "Importálás"), () => { if (Pick("ZIP|*.zip") is { } path) Restore(path); }));
        if (Directory.Exists(Saves))
        {
            bar.Children.Add(Btn(T("Back up", "Másolat készítése"), () => TaskRun("ZIP", token => Task.Run(() => Backup(true), token)), true));
            bar.Children.Add(Btn(T("Open folder", "Mappa"), () => Open(Saves)));
            var scan = SaveScanner.Scan(Saves);
            Add(Card(Label("LarpCity     /     " + (scan.Bytes / 1048576d).ToString("N1") + " MB"), Txt(Saves),
                Stack(scan.Slots.Select(s => Txt($"{s.Container}    {SaveScanner.FormatProgress(s.Progress)}    {s.Title}    {s.SavedAtUtc.ToLocalTime():g}")).ToArray())));
        }
        else Add(Txt(T("No saves found.", "Nincs mentés.")));
        Add(bar, Label(T("Backup history   /   10 slots", "Előzmények   /   10 hely")));
        foreach (var b in backups.List())
        {
            var file = backups.PathOf(b);
            Add(Card(Txt($"{b.Title}   {SaveScanner.FormatProgress(b.Progress)}", 17, "Ink", true), Txt($"{b.CreatedUtc.ToLocalTime():g}    {b.Bytes / 1048576d:F1} MB", 13, "Soft"),
                Row(Btn(T("Restore", "Visszaállítás"), () => Restore(file)), Btn(T("Lock", "Zárolás"), () => { Edit(); backups.SetLocked(b, !b.Locked); Go(page); }, b.Locked),
                Btn(T("Export", "Exportálás"), () => { var d = new SaveFileDialog { FileName = b.File, Filter = "ZIP|*.zip" }; if (d.ShowDialog() == true) File.Copy(file, d.FileName, true); }),
                Btn(T("Delete", "Törlés"), () => { Edit(); if (!b.Locked && Ask(b.File + " ?")) { backups.Delete(b); Go(page); } else if (b.Locked) Notice(T("Locked", "Zárolva")); }))));
        }
    }
    void Tools()
    {
        Diagnostics();
        Add(Card(Label(T("System", "Rendszer")), Txt(Hardware()), Txt(Root), Btn(T("Application files", "Alkalmazásfájlok"), () => Open(Root))));
        foreach (var drive in DriveInfo.GetDrives().Where(x => x.DriveType == DriveType.Fixed && x.IsReady))
            Add(Txt($"{drive.Name}   {drive.AvailableFreeSpace / 1073741824d:F1} GB   /   {drive.TotalSize / 1073741824d:F1} GB"));
        if (Installed)
        {
            var platform = LarpCityBuild.InstalledPlatform(Runner);
            Add(Card(Label("LarpCity    /    " + Build), Txt(Runner), Txt(platform != null && LarpCityBuild.CanUpdate(Runner, platform) ?
                T("Platform check passed", "Platformellenőrzés sikerült") : T("Use a FULL release", "FULL kiadás szükséges")), Btn(T("Open", "Megnyitás"), () => Open(Runner))));
        }
        foreach (var dir in new[] { Root, Path.Combine(Runner, "logs") }.Where(Directory.Exists))
            foreach (var file in Directory.EnumerateFiles(dir, "*.log").Take(20))
                Add(Btn(Path.GetFileName(file), () => LogView(file)));
    }
}
