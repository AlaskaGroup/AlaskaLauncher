using System.Text.RegularExpressions;
using System.Windows.Controls.Primitives;
namespace AlaskaLauncher;

public partial class MainWindow
{
    Release[] releases = [];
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
        if (GameFinder.ExeIn(path) is not { } exe) throw new IOException(T("Choose the folder containing game_scarlett_master.exe"));
        p.Game = Path.GetDirectoryName(exe)!;
        Save();
        ManagedRunners.SyncAll(Root, p.Game);
        Go(page);
    }
    void Locate()
    {
        Edit();
        if (Folder() is not { } path) return;
        if (!File.Exists(Path.Combine(path, "bin", "larp.exe"))) throw new IOException(T("Missing bin/larp.exe"));
        RunnerPackage.RequireRealFolder(path);
        if (Ask(T("Trust this installation and its native plugins?")))
            Change(() => p.Folder = path);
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
        Add(Txt(T("Choose a runner and your game folder to start playing."),14,"Soft"));
        var name = new TextBox { Text = p.Name, Width = 210, MaxLength = 24 };
        void Apply(bool done)
        {
            if (!Regex.IsMatch(name.Text.Trim(), @"^[\p{L}\p{N} _.-]{1,24}$")) throw new ArgumentException(T("Enter a valid player name."));
            p.Name = name.Text.Trim(); p.Ready |= done; Save(); Go(done ? "Home" : page);
        }
        Add(Card(Label(T("Local profile")), Row(name, Btn(T("Save"), () => Apply(false), true),
            Btn("English", () => Change(() => p.Language = "en"), p.Language == "en"),
            Btn("Deutsch", () => Change(() => p.Language = "de"), p.Language == "de"),
            Btn("Magyar", () => Change(() => p.Language = "hu"), p.Language == "hu"))),
            Card(Label(T("Game installation")), Txt(GameOk ? p.Game : T("Select your own unpacked game.")),
            Row(Btn(T("Browse folder"), () => GamePath(Folder())), Btn("game_scarlett_master.exe", () => GamePath(Path.GetDirectoryName(Pick("Game|game_scarlett_master.exe")))))),
            Card(Label(T("Hardware")), Txt(Hardware())), Card(Label("LarpCity"), Txt(Installed ? Runner : T("Not installed")),
            Row(Btn(T("Locate"), Locate), Btn(T("Launch"), () => Go("Launch")))));
        Add(Btn(T("Find games automatically"), () => TaskRun("Game Finder", async token =>
            found = await Task.Run(() => GameFinder.Search(InstallFinder.DefaultRoots(), token).ToArray(), token))));
        foreach (var game in found) Add(Btn(game, () => GamePath(Path.GetDirectoryName(game))));
        Add(Row(Btn(T("Continue to Home"), () => Apply(true), true)));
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
            if (!p.Safe)
            {
                var store = ModsStore;
                var mods = store.List();
                store.CheckEnabledFiles(mods);
                if (mods.Any(m => m.BuiltIn && m.Enabled && (m.Build != Build || !Compatible(Trusted()))))
                    throw new IOException(T("GeroMod6 compatibility changed. Disable it or launch without mods."));
            }
            if (p.Folder == "" && p.RunnerKey != "") ManagedRunners.Sync(Runner, p.Game);
            Configure(start, console);
            using var process = Process.Start(start) ?? throw new IOException(Exe);
            playing = true;
            var timer = Stopwatch.StartNew();
            p.Last = DateTime.UtcNow;
            SetGameActivity(true);
            Go(page);
            var logo = new LoadingWindow(false) { Owner = this };
            try
            {
                logo.Show();
                await MonitorSession(process, logo);
            }
            finally
            {
                if (logo.IsVisible) logo.Close();
                SetGameActivity(false);
            }
            p.Seconds += (long)timer.Elapsed.TotalSeconds; Save();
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
        if (busy) { liveProgress = Txt(progress); Add(Card(liveProgress, Btn(T("Cancel download"), () => transfer?.Cancel()))); }
        foreach (var h in history) Add(Card(Txt(h)));
        if (history.Count > 0) Add(Btn(T("Clear history"), () => { history.Clear(); Go(page); }));
        if (Directory.Exists(Path.Combine(Root, "downloads"))) Add(Btn(T("Downloads folder"), () => Open(Path.Combine(Root, "downloads"))));
        if (!busy && history.Count == 0) Add(Card(Txt(T("No tasks this session."))));
    }
    void InstallVariant(string key, Release? selected = null, Asset? package = null, bool update = false)
    {
        TaskRun("LarpCity · "+key, async token =>
        {
            if (selected == null && releases.Length == 0) releases = await Library.Releases(token);
            var platform = "Windows-"+key;
            var r = selected ?? releases.Where(item=>!item.prerelease && item.assets.Any(x=>x.Platform==platform))
                .OrderByDescending(item=>item.published_at).FirstOrDefault()
                ?? throw new IOException(T("No stable package available."));
            var full = package ?? r.assets.First(x=>x.Platform==platform);
            if (full.Platform != platform) throw new InvalidDataException(full.name);
            var folder = ManagedRunners.Folder(Root,key);
            RunnerPackage.RequireRealFolder(folder);
            var a = r.Select(full, folder, update);
            if (!Ask($"{a.name}   /   {a.size / 1048576d:N1} MB\n{folder}\n" + T("Install this native release from larpcity/larp?")))
                throw new OperationCanceledException();
            var elapsed = Stopwatch.StartNew();
            var report = new Progress<long>(n =>
            {
                if (!busy) return;
                double speed = n / Math.Max(.1,elapsed.Elapsed.TotalSeconds);
                progress = $"{a.name}    {n * 100 / a.size}%    {n / 1048576d:N1} / {a.size / 1048576d:N1} MB    {speed / 1048576d:N1} MB/s";
                liveProgress.Text = progress; Notice(progress); Activity.Text = $"↓ {n * 100 / a.size}%";
            });
            var store = new ModLibrary(folder,Idle);
            var gero = ManagedRunners.Installed(Root,key) ? store.List().FirstOrDefault(m=>m.BuiltIn && m.Enabled) : null;
            var oldBuild = RunnerTag(folder)+" / "+LarpCityBuild.InstalledPlatform(folder);
            if (gero != null && (r.tag_name != RunnerTag(folder) || !LarpCityBuild.CanUpdate(folder,platform)))
            {
                if (!Ask(T("Disable GeroMod6 before changing builds?"))) throw new OperationCanceledException();
                store.Toggle(gero,oldBuild);
            }
            try
            {
                await Library.Install(a,r.tag_name,folder,Path.Combine(Root,"downloads"),Idle,report,token,key,p.Game);
            }
            catch
            {
                if (gero != null && gero.Build == oldBuild && store.List().FirstOrDefault(m=>m.BuiltIn) is {Enabled:false} disabled)
                    store.Toggle(disabled,oldBuild);
                throw;
            }
            Activate(key);
            TryBundle(false);
        });
    }

    static string RunnerTag(string folder)
    {
        var file = Path.Combine(folder,".alaska-version");
        return File.Exists(file) ? File.ReadAllText(file).Trim() : "";
    }

    void Activate(string key)
    {
        if (!ManagedRunners.Installed(Root,key)) throw new IOException(T("Not installed"));
        ManagedRunners.Sync(ManagedRunners.Folder(Root,key),p.Game);
        p.Folder = "";
        p.RunnerKey = platformFilter = key;
        Save();
    }

    void RemoveVariant(string key)
    {
        Edit();
        var folder = ManagedRunners.Folder(Root,key);
        if (!Ask(folder+"\n\n"+T("Delete this emulator? Saves, settings and mods will be kept in runner-backups."))) return;
        var backup = ManagedRunners.Remove(Root,key,p.Game);
        if (p.RunnerKey == key)
            p.RunnerKey = ManagedRunners.Keys.FirstOrDefault(k=>ManagedRunners.Installed(Root,k)) ?? "";
        if (string.Equals(p.Folder,folder,StringComparison.OrdinalIgnoreCase)) p.Folder="";
        Save();
        Go(page);
        Notice(backup == null ? T("Not installed") : T("Backup")+"   ·   "+backup);
    }

    void RunnerPackages()
    {
        if (Installed && (p.Folder != "" || p.RunnerKey == ""))
            Add(Card(Label("LarpCity    " + Build),Txt(Runner),Row(Btn(T("Open folder"),()=>Open(Runner)),
                Btn(p.Folder!="" ? T("Forget") : T("Archive installation"),()=>
                {
                    Edit();
                    if (!Ask(Runner+"\n"+T("Keep all files and detach?"))) return;
                    if (p.Folder=="") Directory.Move(Runner,Runner+".archive-"+Guid.NewGuid());
                    Change(()=>p.Folder="");
                }))));
        var key=platformFilter;
        var target=ManagedRunners.Folder(Root,key);
        if (releases.Length == 0) Add(Card(Txt(T("Check releases to load available Windows packages."))));
        foreach (var r in releases)
        {
            var builds = r.assets.Where(a => a.Platform == "Windows-" + platformFilter).ToArray();
            if (builds.Length == 0) continue;
            var actions = Row();
            foreach (var a in builds)
            {
                bool update = ManagedRunners.Installed(Root,key) && LarpCityBuild.CanUpdate(target, a.Platform!) &&
                    Version.TryParse(RunnerTag(target).TrimStart('v'), out var old) && Version.TryParse(r.tag_name.TrimStart('v'), out var latest) && latest > old;
                if (update) actions.Children.Add(Btn(T("Update") + " " + a.Platform, () => InstallVariant(key, r, a, true), true));
                actions.Children.Add(Btn($"{a.Platform}   FULL   {a.size / 1048576d:F0} MB", () => InstallVariant(key, r, a, false)));
            }
            if (actions.Children.Count > 0) Add(Card(Label($"LarpCity    {r.tag_name}    /    {r.published_at:d}    {(r.prerelease ? "PRE" : "")}"),
                actions, Notes(r.body ?? "—")));
        }
    }
}
