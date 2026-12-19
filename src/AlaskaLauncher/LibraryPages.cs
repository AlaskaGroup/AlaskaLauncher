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
    string ActivePort => p.Port is "Vodka" or "Victory" ? p.Port : "LarpCity";
    void GamePath(string? path)
    {
        if (path == null) return;
        Edit();
        if (GameFinder.ExeIn(path) is not { } exe) throw new IOException(T("Choose the folder containing game_scarlett_master.exe"));
        p.Game = Path.GetDirectoryName(exe)!;
        Save();
        ManagedRunners.SyncAll(Root, p.Game);
        EnsureOfficialBundle("Vodka");
        EnsureOfficialBundle("LarpCity");
        Go(page);
    }
    void Locate()
    {
        Edit();
        if (Folder() is not { } path) return;
        if (!File.Exists(Path.Combine(path, "bin", "larp.exe"))) throw new IOException(T("Missing bin/larp.exe"));
        RunnerPackage.RequireRealFolder(path);
        if (Ask(T("Trust this installation and its native plugins?")))
            Change(() => { p.Folder = path; p.Port = "LarpCity"; p.UseVodka = false; });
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
        var profile=Card(Label(T("Local profile")), Row(name, Btn(T("Save"), () => Apply(false), true)),Row(
            Btn("English", () => Change(() => p.Language = "en"), p.Language == "en"),
            Btn("Deutsch", () => Change(() => p.Language = "de"), p.Language == "de"),
            Btn("Magyar", () => Change(() => p.Language = "hu"), p.Language == "hu")));
        var gameCard=Card(Label(T("Game installation")), Txt(GameOk ? p.Game : T("Select your own unpacked game.")),
            Row(Btn(T("Browse folder"), () => GamePath(Folder())), Btn(T("Select game EXE"), () => GamePath(Path.GetDirectoryName(Pick("Game|game_scarlett_master.exe"))))),
            Row(ActionLink(T("Find games automatically"), () => TaskRun("Game Finder", async token =>
                found = await Task.Run(() => GameFinder.Search(InstallFinder.DefaultRoots(), token).ToArray(), token)))));
        Add(Columns(profile,gameCard),Card(Label(T("Hardware")), Txt(Hardware())));
        foreach (var game in found) Add(Btn(game, () => GamePath(Path.GetDirectoryName(game))));
        Add(Row(Btn(T("Continue to Home"), () => Apply(true), true)));
    }
    async void Play()
    {
        try
        {
            Edit();
            if (!GameOk) throw new IOException(GameExe);
            var port = ActivePort;
            EnsureOfficialBundle(port);
            if (!p.Safe && (port is "Vodka" or "LarpCity")) EnsureVehicleProjects();
            var vodka = port == "Vodka";
            var victory = port == "Victory";
            ProcessStartInfo start;
            if (vodka)
            {
                var folder = ManagedRunners.Folder(Root,"Vodka");
                RunnerPackage.RequireRealFolder(folder);
                if (!ManagedRunners.Installed(Root,"Vodka")) throw new IOException(T("Not installed"));
                ManagedRunners.Sync(folder,p.Game);
                var mods = ModsStoreFor("Vodka");
                var installedMods = mods.List();
                if (!p.Safe)
                {
                    mods.CheckEnabledFiles(installedMods);
                    if (installedMods.Any(m => m.BuiltIn && m.Enabled) &&
                        (Trusted(port) is not { } bundle || !GeroCompatible(port, bundle) ||
                         installedMods.Any(m => m.BuiltIn && m.Enabled && m.Build != bundle.Build)))
                        throw new IOException(T("GeroMod6 compatibility changed. Disable it or launch without mods."));
                }
                var coop = !p.Safe && installedMods.Any(m => m.Id.Equals(CoopInstaller.Id, StringComparison.OrdinalIgnoreCase) && m.Enabled);
                var coopExe = Path.Combine(folder,"vodka-coop.exe");
                if (coop && !File.Exists(coopExe)) throw new IOException(T("4PlayersCoop is missing. Reinstall it from Mods."));
                start = new ProcessStartInfo(coop ? coopExe : Path.Combine(folder,"vodka.exe")) {
                    UseShellExecute=false, CreateNoWindow=true, WorkingDirectory=folder,
                    RedirectStandardOutput=true, RedirectStandardError=true,
                    StandardOutputEncoding=System.Text.Encoding.UTF8, StandardErrorEncoding=System.Text.Encoding.UTF8,
                    ArgumentList={"run",GameExe,"--execute","--console","series-s"}
                };
                if (coop || p.SkipGameIntro)
                {
                    start.ArgumentList.Add("--");
                    start.ArgumentList.Add("-skipToIIS");
                }
                if (coop)
                {
                    var dataDir = PortPaths.Data("Vodka",folder);
                    var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                    var cacheDir = Directory.Exists(Path.Combine(folder,"cache")) ? Path.Combine(folder,"cache") : Path.Combine(local,"larp","cache");
                    Directory.CreateDirectory(dataDir);
                    Directory.CreateDirectory(cacheDir);
                    Directory.CreateDirectory(Path.Combine(folder,"runtime","logs"));
                    start.Environment["LARP_GAME_DIR"]=p.Game;
                    start.Environment["LARP_DATA_DIR"]=dataDir;
                    start.Environment["LARP_CACHE_DIR"]=cacheDir;
                    if (File.Exists(VodkaBindingsFile)) start.Environment["LARP_MNK_BINDINGS"]=VodkaBindingsFile;
                    if (Directory.Exists(Path.Combine(folder,"shader-replace"))) start.Environment["LARP_SHADER_REPLACE"]=Path.Combine(folder,"shader-replace");
                    start.Environment["LARP_NO_MODS"]="1";
                    start.Environment["LARP_DUALSENSE"]="auto";
                    start.Environment["LARP_DS_TRIGGERS"]="0";
                    start.Environment["LARP_DS_HAPTICS"]="0";
                    start.Environment["LARP_LOG"]="info";
                    start.Environment["NO_COLOR"]="1";
                    start.Environment["VICTORY_SCRIPTHOOK"]="1";
                    start.Environment["VICTORY_SCRIPTHOOK_DIR"]=Path.Combine(folder,"runtime");
                }
                foreach (var (name, path) in new (string Name, string Path)[] {
                    ("LARP_DLSS_PATH", Path.Combine(folder,"dlss")),
                    ("LARP_STREAMLINE_DIR", Path.Combine(folder,"streamline")),
                    ("LARP_MFG_UNLOCKER", Path.Combine(folder,"mfg","MFGUnlocker.dll")),
                    ("LARP_FSR_PATH", Path.Combine(folder,"fsr")),
                    ("LARP_XESS_PATH", Path.Combine(folder,"xess")) })
                    if (Directory.Exists(path) || File.Exists(path)) start.Environment[name]=path;
                if (File.Exists(Path.Combine(folder,"SDL3.dll"))) start.Environment["LARP_SDL_PATH"]=folder;
                if (p.Safe) start.Environment["LARP_NO_MODS"]="1";
                else if (!coop && installedMods.Any(m=>m.BuiltIn && m.Enabled))
                {
                    start.Environment.Remove("LARP_NO_MODS");
                    start.Environment.TryAdd("LARP_MODS_DIR",Path.Combine(folder,"mods"));
                }
            }
            else if (victory)
            {
                var folder = ManagedRunners.Folder(Root,"Victory");
                RunnerPackage.RequireRealFolder(folder);
                if (!ManagedRunners.Installed(Root,"Victory")) throw new IOException(T("Not installed"));
                ManagedRunners.Sync(folder,p.Game);
                var dataDir = Path.Combine(folder,"data");
                var cacheDir = Path.Combine(folder,"cache");
                Directory.CreateDirectory(dataDir);
                Directory.CreateDirectory(cacheDir);
                start = new ProcessStartInfo(Path.Combine(folder,"victory-amd.exe")) {
                    UseShellExecute=false, CreateNoWindow=true, WorkingDirectory=folder,
                    RedirectStandardOutput=true, RedirectStandardError=true,
                    StandardOutputEncoding=System.Text.Encoding.UTF8, StandardErrorEncoding=System.Text.Encoding.UTF8,
                    ArgumentList={"run",GameExe,"--execute","--console","series-s"}
                };
                start.Environment["BOGDY_GAME_DIR"]=p.Game;
                start.Environment["BOGDY_DATA_DIR"]=dataDir;
                start.Environment["BOGDY_CACHE_DIR"]=cacheDir;
                if (Directory.Exists(Path.Combine(folder,"fsr"))) start.Environment["BOGDY_FSR_PATH"]=Path.Combine(folder,"fsr");
                if (Directory.Exists(Path.Combine(folder,"dlss"))) start.Environment["BOGDY_DLSS_PATH"]=Path.Combine(folder,"dlss");
                start.Environment["BOGDY_PROMPTS"]="auto";
                start.Environment["BOGDY_PRELOAD_THREADS"]="max";
                if (p.Safe) start.Environment["LARP_NO_MODS"]="1";
            }
            else
            {
                RequireRunner();

                var menu = Path.Combine(Data, "menu_style.ini");
                var originalMenu = Read(menu);
                var chosenConsole = originalMenu.LastOrDefault(r => r.Key == "console" && (r.Value is "series-s" or "series-x"))?.Value;
                var chosenMode = originalMenu.LastOrDefault(r => r.Key == "display_mode" && (r.Value is "windowed" or "borderless"))?.Value;
                if (!File.Exists(Path.Combine(Data, "settings.ini")))
                    ApplyFirstRunRecommendations();
                var afterRecommendations = Read(menu);
                // LarpCity's proposal may also name a console or window mode. An
                // earlier launcher choice wins; a missing one follows the proposal.
                if (chosenConsole != null && afterRecommendations.LastOrDefault(r => r.Key == "console")?.Value != chosenConsole)
                {
                    try { LarpCitySettings.SelectLaunchConsole(menu, chosenConsole == "series-s"); }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                }
                if (chosenMode != null && afterRecommendations.LastOrDefault(r => r.Key == "display_mode")?.Value != chosenMode)
                {
                    try { LarpCitySettings.SelectLaunchDisplayMode(menu, chosenMode == "borderless"); }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                }
                var savedConsole = chosenConsole ?? afterRecommendations.LastOrDefault(r => r.Key == "console")?.Value;
                var console = LarpCitySettings.LaunchConsole(savedConsole, GraphicsMemory.DedicatedMiB());
                if (savedConsole is not ("series-s" or "series-x"))
                {
                    try { LarpCitySettings.SelectLaunchConsole(menu, console == "series-s"); }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                }
                var savedMode = chosenMode ?? afterRecommendations.LastOrDefault(r => r.Key == "display_mode")?.Value;
                var displayMode = LarpCitySettings.LaunchDisplayMode(savedMode);
                if (savedMode is not ("windowed" or "borderless"))
                {
                    try { LarpCitySettings.SelectLaunchDisplayMode(menu, displayMode == "borderless"); }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                }
                start = new ProcessStartInfo(Exe) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Runner,
                    RedirectStandardOutput = true, RedirectStandardError = true,
                    StandardOutputEncoding = System.Text.Encoding.UTF8, StandardErrorEncoding = System.Text.Encoding.UTF8 };
                if (!p.Safe)
                {
                    var store = ModsStoreFor(port);
                    var mods = store.List();
                    store.CheckEnabledFiles(mods);
                    if (mods.Any(m => m.BuiltIn && m.Enabled && (m.Build != Build || !GeroCompatible(port, Trusted(port)))))
                        throw new IOException(T("GeroMod6 compatibility changed. Disable it or launch without mods."));
                }
                if (p.Folder == "" && p.RunnerKey != "") ManagedRunners.Sync(Runner, p.Game);
                Configure(start, console);
                start.Environment["LARP_DISPLAY_MODE"] = displayMode;
            }
            if (p.PendingResolution.TryGetValue(port, out var size))
            {
                var file = PortSettingsPath(port);
                var row = Read(file).LastOrDefault(r => r.Key == "resolution");
                RunnerPackage.RequireRealFolder(Path.GetDirectoryName(file)!);
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                CnfIni.Save(file, row?.Section ?? "picture", "resolution", size, row?.Value);
                p.PendingResolution.Remove(port);
                Save();
            }
            if (vodka)
            {
                // VODKA ignores a resolution line in settings.ini: its Resolution option is
                // applied at launch through LARP_RESOLUTION (and the built-in ultrawide
                // patches for sizes outside its own list, such as 2560x1080).
                var chosenResolution = Read(PortSettingsPath("Vodka")).LastOrDefault(r => r.Key == "resolution")?.Value;
                VodkaResolution.Apply(start, ManagedRunners.Folder(Root, "Vodka"), chosenResolution,
                    message => Log("Vodka resolution: " + message, ConsoleLevel.Warn));
            }
            Log("Starting " + PortTitle(port), ConsoleLevel.Start);
            using var process = Process.Start(start) ?? throw new IOException(Exe);
            var exit = process.WaitForExitAsync();
            var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var caption = GameCaption.Watch(process, exit, ready);
            var stdout = PumpOutputAsync(process.StandardOutput);
            var stderr = PumpOutputAsync(process.StandardError);
            playing = true;
            var timer = Stopwatch.StartNew();
            p.Last = DateTime.UtcNow;
            SetGameActivity(true);
            Go(page);
            var logo = p.SkipSplash ? null : new LoadingWindow(false) { Owner = this };
            try
            {
                logo?.Show();
                await MonitorSession(exit, ready.Task, caption, logo);
            }
            finally
            {
                if (logo?.IsVisible == true) logo.Close();
                SetGameActivity(false);
            }
            await Task.WhenAny(Task.WhenAll(stdout, stderr), Task.Delay(TimeSpan.FromSeconds(2)));
            p.Seconds += (long)timer.Elapsed.TotalSeconds; Save();
            Notice(PortTitle(port)+"   /   "+process.ExitCode);
            if (process.ExitCode == 0) Log(PortTitle(port) + " exited with code 0", ConsoleLevel.Info);
            else Log("Error: " + PortTitle(port) + " exited with code " + process.ExitCode, ConsoleLevel.Error);
            if (p.AutoSave)
            {
                try
                {
                    var saves = PortSavesPath(port);
                    if (Directory.Exists(saves) && SaveScanner.Scan(saves).HasSaves)
                        await Task.Run(() => Backup(false, port));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException) { Notice(ex.Message); }
            }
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
        Log("Starting " + title, ConsoleLevel.Start);
        try { await run(transfer.Token); progress = title + "   ✓"; Log(title + " completed", ConsoleLevel.Info); }
        catch (OperationCanceledException) { progress = title + "   ×"; Log("Warning: " + title + " cancelled", ConsoleLevel.Warn); }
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
        if (!busy && history.Count == 0) Add(EmptyState("download",T("No tasks this session.")));
        foreach (var h in history)
        {
            var line=new DockPanel();
            line.Children.Add(Square("download"));
            line.Children.Add(Txt(h,14,"Ink",true));
            Add(Card(line));
        }
        var actions=Row();
        if (history.Count > 0) actions.Children.Add(Btn(T("Clear history"), () => { history.Clear(); Go(page); }));
        if (Directory.Exists(Path.Combine(Root, "downloads"))) actions.Children.Add(Btn(T("Downloads folder"), () => Open(Path.Combine(Root, "downloads"))));
        Add(actions);
    }
    void InstallVariant(string key, Release? selected = null, Asset? package = null, bool update = false, bool local = false)
    {
        TaskRun("LarpCity · "+key, async token =>
        {
            if (!local && selected == null) releases = await Library.Releases(token);
            var platform = "Windows-"+key;
            var r = local ? null : selected ?? releases.FirstOrDefault(item=>!item.prerelease && item.assets.Any(x=>x.Platform==platform));
            if (r==null)
            {
                var file=Pick("LarpCity "+key+" FULL ZIP|*.zip") ?? throw new OperationCanceledException();
                r=await LarpPackage.FromZip(file,key,token);
            }
            var full = package ?? r.assets.First(x=>x.Platform==platform);
            if (full.Platform != platform) throw new InvalidDataException(full.name);
            var folder = ManagedRunners.Folder(Root,key);
            RunnerPackage.RequireRealFolder(folder);
            var a = r.Select(full, folder, update);
            if (InstallPrompt(r.tag_name, key, a, folder, update).ShowDialog() != true)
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
            EnsureOfficialBundle("LarpCity");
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
        p.Port = "LarpCity"; p.UseVodka = false; p.RunnerKey = platformFilter = key;
        p.SelectedPort = selectedPort = "LarpCity";
        Save();
    }

    void RemoveVariant(string key)
    {
        Edit();
        var folder = ManagedRunners.Folder(Root,key);
        if (!Ask(folder+"\n\n"+T("Delete this emulator? Saves, settings and mods will be kept in runner-backups."))) return;
        var backup = ManagedRunners.Remove(Root,key,p.Game);
        if (key == "Vodka") p.UseVodka = false;
        if (key is "Vodka" or "Victory" && p.Port == key) p.Port = "LarpCity";
        if (selectedPort == key) { selectedPort = ActivePort; p.SelectedPort = selectedPort; }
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
        if (!showPackages) return;
        var latest=releases.Where(r=>!r.prerelease && r.assets.Any(a=>a.Platform=="Windows-"+key)).OrderByDescending(r=>r.published_at).FirstOrDefault();
        var summary=Txt(latest==null ? T("No stable package available.") : T("Latest")+"   "+latest.tag_name+(ManagedRunners.Installed(Root,key) ? "   ·   "+T(Newer(target,latest) ? "Update available" : "Up to date") : ""),16,"Mint",true);
        summary.HorizontalAlignment=HorizontalAlignment.Center; Add(summary);
        foreach (var r in releases)
        {
            var builds = r.assets.Where(a => a.Platform == "Windows-" + platformFilter).ToArray();
            if (builds.Length == 0) continue;
            var actions = Row();
            foreach (var a in builds)
            {
                bool update = ManagedRunners.Installed(Root,key) && LarpCityBuild.CanUpdate(target, a.Platform!) &&
                    Newer(target,r);
                if (update) actions.Children.Add(Btn(T("Update") + " " + a.Platform, () => InstallVariant(key, r, a, true), true));
                actions.Children.Add(Btn($"{a.Platform}   FULL   {a.size / 1048576d:F0} MB", () => InstallVariant(key, r, a, false)));
            }
            if (actions.Children.Count > 0) Add(Card(Label($"LarpCity    {r.tag_name}    /    {key}"),
                actions));
        }
    }
}
