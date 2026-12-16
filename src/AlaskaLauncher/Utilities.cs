namespace AlaskaLauncher;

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
        if (!manual && ModsStore.BundleRemoved) return;
        if (Compatible(b)) ModsStore.Install(BundleFile, b!.Version, b, Build);
        else if (manual) throw new IOException(T("No compatible bundle."));
    }
    bool PreviewMod(string paths) => Dispatcher.Invoke(() => Ask(T("Install these files?") + "\n" + paths));
    void Profiles(List<Plugin> mods)
    {
        var path = Path.Combine(Runner, ".alaska-mods", "profiles.json");
        var profiles = File.Exists(path) ? JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, bool>>>(File.ReadAllText(path)) ?? new() : new();
        var box = new TextBox { MaxLength = 32, Width = 170 };
        var row = Row(box, Btn(T("Save profile"), () =>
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
        Add(Card(Label(T("Mod profiles")), row));
    }
    void Import(string? replace = null)
    {
        RequireRunner(); Edit();
        if (Pick("Mod|*.zip;*.dll;*.asi;*.luau") is not { } file) return;
        if (!Ask(T("Native mods can run code. Trust this package?") + "\n" + file)) return;
        TaskRun(Path.GetFileName(file), token => Task.Run(() => ModsStore.Install(file, "Local", replace: replace, preview: PreviewMod), token));
    }
    string modFilter = "", modQuery = "", catalogFilter = "", catalogQuery = "";
    bool profilesOpen, fetching, catalogFailed;
    async void RefreshCatalog()
    {
        if (fetching) return;
        fetching = true;
        try { feed = await catalog.FetchAsync(default); catalogFailed = false; }
        catch (Exception ex) when (ex is IOException or InvalidDataException or System.Net.Http.HttpRequestException or JsonException or OperationCanceledException)
        { catalogFailed = true; }
        finally { fetching = false; if (page is "Mods" or "AddMods" && IsLoaded) modRefresh?.Invoke(); }
    }

    void FetchMod(PortwatchMod m) => TaskRun(m.Name, async token =>
    {
        var assets = await catalog.ReleasesAsync(m, token);
        var a = assets.FirstOrDefault(x => Path.GetExtension(x.Name).ToLowerInvariant() is ".zip" or ".dll" or ".asi" or ".luau");
        if (a == null || Path.GetFileName(a.Name) != a.Name || a.Name.Contains(':')) throw new IOException(T("No supported asset."));
        if (!Ask($"https://github.com/{m.Repo}   /   {a.Tag}\n{a.Label}\nSHA-256   {a.Sha256}\n" + T("Native code. Confirm compatibility and trust before installation."))) throw new OperationCanceledException();
        using var download = await catalog.DownloadAsync(a, null, token);
        var dest = Path.Combine(Directory.CreateDirectory(Path.Combine(Root, "downloads", Guid.NewGuid().ToString("N"))).FullName, a.Name);
        download.Position = 0;
        await using (var file = File.Create(dest)) await download.CopyToAsync(file, token);
        await Task.Run(() => ModsStore.Install(dest, a.Tag, replace: m.Repo, preview: PreviewMod), token);
    });

    readonly SaveBackupStore backups = new(Path.Combine(Root, "backups", "saves"));
    void Backup(bool manual, string port)
    {
        var saves = PortSavesPath(port);
        var scan = SaveScanner.Scan(saves);
        if (!scan.HasSaves) throw new IOException(T("No recognized slots."));
        if (backups.Create(saves, PortTitle(port), SaveScanner.ContentHash(saves), scan, manual).Outcome == SaveBackupStore.Outcome.AllLocked)
            throw new IOException(T("Unlock a backup first."));
    }
    void Restore(string file, string port)
    {
        Edit();
        RequirePort(port);
        var saves = PortSavesPath(port);
        if (Ask(T("Replace saves? Previous folder will be kept.")))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(saves)!);
            TaskRun("ZIP", token => Task.Run(() => Library.Restore(file, saves), token));
        }
    }
    void MigrateSaves(string source, string target)
    {
        try
        {
            Edit();
            if (source == target) return;
            if (!InstalledPorts().Contains(target)) throw new IOException(T("Not installed"));
            var from = PortSavesPath(source);
            var to = PortSavesPath(target);
            if (!Directory.Exists(from) || !SaveScanner.Scan(from).HasSaves) throw new IOException(T("No recognized slots."));
            var message = string.Format(T("Migrate all saves from {0} to {1}?"), PortTitle(source), PortTitle(target)) +
                "\n\n" + from + "\n→ " + to + "\n\n" +
                T("This replaces every save in the target port. A backup of its previous saves is kept. The source saves stay in place.");
            if (!Ask(message, T("Migrate saves"))) return;
            p.SavesPort = target;
            Save();
            TaskRun(T("Migrate saves"), token => Task.Run(() =>
                SaveMigration.Migrate(from, to, backups, PortTitle(source), PortTitle(target), token), token));
        }
        catch (Exception ex) { Error(ex); }
    }
    void BackupPage(string port)
    {
        Add(Label(T("Backup history   /   10 slots")));
        foreach (var b in backups.List())
        {
            var file = backups.PathOf(b);
            Add(Card(Txt($"{b.Title}   {SaveScanner.FormatProgress(b.Progress)}", 17, "Ink", true), Txt($"{b.CreatedUtc.ToLocalTime():g}    {b.Bytes / 1048576d:F1} MB    {b.Source}", 13, "Soft"),
                Row(Btn(T("Restore"), () => Restore(file, port)), Btn(T("Lock"), () => { Edit(); backups.SetLocked(b, !b.Locked); Go(page); }, b.Locked),
                Btn(T("Export"), () => { var d = new SaveFileDialog { FileName = b.File, Filter = "ZIP|*.zip" }; if (d.ShowDialog() == true) File.Copy(file, d.FileName, true); }),
                Btn(T("Delete"), () => { Edit(); if (!b.Locked && Ask(b.File + " ?")) { backups.Delete(b); Go(page); } else if (b.Locked) Notice(T("Locked")); }))));
        }
    }
    void Tools()
    {
        Diagnostics();
        Add(Card(Label(T("System")), Txt(Hardware()), Txt(Root), Btn(T("Application files"), () => Open(Root))));
        foreach (var drive in DriveInfo.GetDrives().Where(x => x.DriveType == DriveType.Fixed && x.IsReady))
            Add(Txt($"{drive.Name}   {drive.AvailableFreeSpace / 1073741824d:F1} GB   /   {drive.TotalSize / 1073741824d:F1} GB"));
        if (Installed)
        {
            var platform = LarpCityBuild.InstalledPlatform(Runner);
            Add(Card(Label("LarpCity    /    " + Build), Txt(Runner), Txt(platform != null && LarpCityBuild.CanUpdate(Runner, platform) ?
                T("Platform check passed") : T("Use a FULL release")), Btn(T("Open"), () => Open(Runner))));
        }
        foreach (var dir in new[] { Root, Path.Combine(Runner, "logs") }.Where(Directory.Exists))
            foreach (var file in Directory.EnumerateFiles(dir, "*.log").Take(20))
                Add(Btn(Path.GetFileName(file), () => LogView(file)));
    }
}
