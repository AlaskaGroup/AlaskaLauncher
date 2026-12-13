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
        else if (manual) throw new IOException(T("No compatible bundle."));
    }
    bool PreviewMod(string paths) => Dispatcher.Invoke(() => Ask(T("Install these files?") + "\n" + paths));
    void Profiles(List<Plugin> mods)
    {
        var path = Path.Combine(Runner, ".melon-mods", "profiles.json");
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
    string modFilter = "", modQuery = "";
    bool profilesOpen, fetching, catalogFailed;
    async void RefreshCatalog()
    {
        if (fetching) return;
        fetching = true;
        try { feed = await catalog.FetchAsync(default); catalogFailed = false; }
        catch (Exception ex) when (ex is IOException or InvalidDataException or System.Net.Http.HttpRequestException or JsonException or OperationCanceledException)
        { catalogFailed = true; }
        finally { fetching = false; if (page is "Mods" or "Catalog" && IsLoaded) Go(page); }
    }

    void Mods()
    {
        var store = ModsStore;
        var list = Installed ? store.List() : [];
        var bundle = Trusted();
        bool available = Compatible(bundle);
        if (feed == null && !catalogFailed && !fetching) RefreshCatalog();
        var title = TitleText(T("Mods"),42); title.Margin = new(0,0,18,0);
        var filters = Row();
        var safe = Pill(T("No mods"), () => Change(() => p.Safe = !p.Safe), p.Safe);
        safe.ToolTip = T("Disable all mods"); filters.Children.Add(safe);
        foreach (var (key, name) in new[] { ("",T("All")), ("local",T("Installed")), ("fun",T("Just for fun")), ("graphics",T("Graphics")) })
            filters.Children.Add(Pill(name, () => { modFilter = key; Go(page); }, modFilter == key));
        if (Installed)
        {
            var plus = Pill("+", () => { profilesOpen = !profilesOpen; Go(page); },profilesOpen);
            plus.ToolTip = T("Mod profiles"); filters.Children.Add(plus);
        }
        var import = ActionLink("↥  " + T("Import mod"), () => { if (Installed) Import(); else Go("Versions"); });
        var runner = Btn("LarpCity               ⌄", () => Go("Versions"));
        runner.Background = B("Ground"); runner.BorderBrush = B("Mute"); runner.Padding = new(12,7,12,7);
        var tools = Row(runner, import); tools.VerticalAlignment = VerticalAlignment.Center;
        filters.VerticalAlignment = VerticalAlignment.Center;
        var filterLine = new DockPanel();
        filterLine.Children.Add(title); filterLine.Children.Add(filters);
        Add(Split(filterLine,tools));
        if (profilesOpen && Installed) Profiles(list);
        var notice = Txt("ⓘ    " + (p.Safe ? "LARP_NO_MODS = 1    ·    " + T("Disabled") : T("Native mods can run code. Only install packages you trust.")),14,"Warn",true);
        Add(new Border { Background = new SolidColorBrush(Color.FromArgb(26,255,190,43)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(90,255,190,43)), BorderThickness = new(1),
            CornerRadius = new(18), Margin = new(0,12,0,7), Padding = new(14,2,14,2), Child = notice });
        var search = SearchBox(165); search.Text = modQuery;
        var toolbar = Row(WithHint(search), ActionLink(fetching ? "Portwatch …" : "↻  Portwatch", RefreshCatalog));
        if (Installed) toolbar.Children.Add(ActionLink(T("Open mods"), () =>
        {
            var path = Path.Combine(Runner,"mods"); Directory.CreateDirectory(path); Open(path);
        }));
        var status = Txt(catalogFailed ? T("Catalog unavailable. Try refreshing.") : available ? "GeroMod6   ·   ViceHook 0.9.0   /   1.0.2.1" :
            T("No verified compatible GeroMod6 bundle available."), 14, "Warn", true);
        Add(Split(status,toolbar));
        var grid = new System.Windows.Controls.Primitives.UniformGrid { Margin = new(-6,0,-6,0), Columns = 4 };
        grid.SizeChanged += (_, e) => grid.Columns = Math.Clamp((int)(e.NewSize.Width / 305),2,5);
        var none = Txt(T("No matching mods."),15,"Soft");
        Add(grid,none);
        void Filter()
        {
            modQuery = search.Text.Trim();
            grid.Children.Clear();
            void Item(Plugin? mod, PortwatchMod? listing = null, bool official = false)
            {
                string name = official ? "GeroMod6" : listing?.Name ?? mod!.Id;
                if (modFilter == "local" && mod == null) return;
                if (listing != null ? !listing.Matches(modQuery, modFilter is "" or "local" ? null : modFilter, null) :
                    modFilter is not ("" or "local") || !name.Contains(modQuery,StringComparison.OrdinalIgnoreCase)) return;
                string description = official ? T("Built-in   /   Official MelonLauncher mod") :
                    listing?.Description ?? T("Imported by you");
                string author = official ? "F12   ·   ViceHook 0.9.0" : listing?.Author ?? T("Local");
                string? version = mod?.Version ?? (official ? bundle?.Version : listing?.Version);
                if (version == "Local") version = null;
                string meta = author + (string.IsNullOrEmpty(version) ? "" : "   ·   " + version);
                bool on = mod?.Enabled == true;
                var state = on ? T("On") : mod != null ? T("Off") : T("Not installed");
                void BundleInstall() => TaskRun("GeroMod6", token => Task.Run(() => TryBundle(true),token));
                void Toggle()
                {
                    if (mod == null)
                    {
                        if (official) BundleInstall();
                        else if (!Installed) Go("Versions");
                        else if (listing?.CanCheckRelease == true) FetchMod(listing);
                        return;
                    }
                    Edit();
                    if (official && !on && !Compatible(Trusted())) throw new IOException("GeroMod6 / 1.0.2.1");
                    store.Toggle(mod,Build); Go(page);
                }
                var toggle = Btn("", Toggle);
                toggle.IsEnabled = mod != null ? !official || on || available : official ? available : listing?.CanCheckRelease == true;
                toggle.ToolTip = mod != null ? on ? T("Disable") : T("Enable") : T("Install");
                toggle.Tag = "pill"; toggle.Background = on ? Accent : Brushes.Transparent;
                toggle.BorderBrush = on ? Accent : B("Soft"); toggle.Width = 48; toggle.Height = 24;
                toggle.Padding = new(5,0,5,0); toggle.Margin = new(0);
                toggle.HorizontalContentAlignment = on ? HorizontalAlignment.Right : HorizontalAlignment.Left;
                toggle.Content = new System.Windows.Shapes.Ellipse { Width = 13, Height = 13, Fill = Brushes.White };
                var badge = Txt(state,12,on ? "Good" : "Ink",true); badge.Margin = new(10,2,10,2);
                var actions = Row(new Border { CornerRadius = new(14), Background = on ? new SolidColorBrush(Color.FromRgb(16,44,40)) : B("Lift"), Child = badge });
                if (listing != null)
                {
                    var web = ActionLink("↗", () => Open(listing.ProjectUrl));
                    web.ToolTip = "Portwatch   " + string.Join("  ",listing.Reports.Select(r=>r.Label)); actions.Children.Add(web);
                }
                if (mod != null)
                {
                    void Icon(string icon, string tip, Action run)
                    {
                        var button = ActionLink(icon,run); button.ToolTip = tip; actions.Children.Add(button);
                    }
                    if (!official)
                    {
                        Icon("↥",T("Update from file"),() => Import(mod.Id));
                        Icon("×",T("Uninstall"),() => { Edit(); if (Ask(T("Remove ") + mod.Id + "?")) { store.Remove(mod); Go(page); } });
                        if (listing?.CanCheckRelease == true) Icon("↻",T("Check releases"),() => FetchMod(listing));
                    }
                    else if (available) Icon("↻",T("Repair / update"),BundleInstall);
                }
                foreach (FrameworkElement action in actions.Children)
                {
                    action.Margin = new(0,0,5,0); action.VerticalAlignment = VerticalAlignment.Center;
                    if (action is Button b) b.Padding = new(4,0,4,0);
                }
                var label = TitleText(name,31); label.HorizontalAlignment = HorizontalAlignment.Center;
                label.TextWrapping = TextWrapping.NoWrap; label.TextTrimming = TextTrimming.CharacterEllipsis;
                label.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 7, ShadowDepth = 2 };
                var banner = Banner(grid.Children.Count,92,new Viewbox { StretchDirection = System.Windows.Controls.StretchDirection.DownOnly, Child = label });
                var detail = Txt(description,14,"Ink",true); var by = Txt(meta,13,"Soft");
                foreach (var t in new[] {detail,by}) { t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; t.Margin = new(0); }
                var bottom = Split(actions,toggle); bottom.Margin = new(0,15,12,0);
                var copy = new Border { Padding = new(13,9,13,12), Child = Stack(detail,by,bottom) };
                grid.Children.Add(new Border { BorderBrush = on ? B("Good") : B("Edge"), BorderThickness = new(1),
                    CornerRadius = new(16), Background = B("Panel"), Margin = new(6), Child = Stack(banner,copy),
                    ToolTip = $"{name}\n{description}\n{meta}\n" + (mod != null ? string.Join(", ",mod.Files.Keys) : listing == null ? "" : string.Join("  ",listing.Reports.Select(r=>r.Label))) });
            }
            Item(list.FirstOrDefault(x=>x.BuiltIn),official:true);
            var published = feed?.Mods.Where(m=>m.Category != "launchers").ToArray() ?? [];
            foreach (var mod in list.Where(x=>!x.BuiltIn))
                Item(mod,published.FirstOrDefault(m=>m.Repo == mod.Id));
            foreach (var m in published.Where(m=>list.All(x=>x.Id != m.Repo))) Item(null,m);
            none.Visibility = grid.Children.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        search.TextChanged += (_,_) => Filter(); Filter();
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
    void Backup(bool manual)
    {
        var scan = SaveScanner.Scan(Saves);
        if (!scan.HasSaves) throw new IOException(T("No recognized slots."));
        if (backups.Create(Saves, "LarpCity", SaveScanner.ContentHash(Saves), scan, manual).Outcome == SaveBackupStore.Outcome.AllLocked)
            throw new IOException(T("Unlock a backup first."));
    }
    void Restore(string file)
    {
        RequireRunner(); Edit();
        if (Ask(T("Replace saves? Previous folder will be kept.")))
            TaskRun("ZIP", token => Task.Run(() => Library.Restore(file, Saves), token));
    }
    void SavePage()
    {
        var bar = Row(Btn(T("Refresh"), () => Go(page)), Btn(T("Import"), () => { if (Pick("ZIP|*.zip") is { } path) Restore(path); }));
        if (Directory.Exists(Saves))
        {
            bar.Children.Add(Btn(T("Back up"), () => TaskRun("ZIP", token => Task.Run(() => Backup(true), token)), true));
            bar.Children.Add(Btn(T("Open folder"), () => Open(Saves)));
            var scan = SaveScanner.Scan(Saves);
            Add(Card(Label("LarpCity     /     " + (scan.Bytes / 1048576d).ToString("N1") + " MB"), Txt(Saves),
                Stack(scan.Slots.Select(s => Txt($"{s.Container}    {SaveScanner.FormatProgress(s.Progress)}    {s.Title}    {s.SavedAtUtc.ToLocalTime():g}")).ToArray())));
        }
        else Add(Txt(T("No saves found.")));
        Add(bar);
        BackupPage();
    }
    void BackupPage()
    {
        if (page == "Backup")
            Add(Split(Heading(T("Save Backup")),Row(Btn(T("Import"), () => { if (Pick("ZIP|*.zip") is { } path) Restore(path); }),
                Btn(T("Back up"), () => TaskRun("ZIP", token => Task.Run(() => Backup(true),token)),true))));
        Add(Label(T("Backup history   /   10 slots")));
        foreach (var b in backups.List())
        {
            var file = backups.PathOf(b);
            Add(Card(Txt($"{b.Title}   {SaveScanner.FormatProgress(b.Progress)}", 17, "Ink", true), Txt($"{b.CreatedUtc.ToLocalTime():g}    {b.Bytes / 1048576d:F1} MB", 13, "Soft"),
                Row(Btn(T("Restore"), () => Restore(file)), Btn(T("Lock"), () => { Edit(); backups.SetLocked(b, !b.Locked); Go(page); }, b.Locked),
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
