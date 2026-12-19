using System.Net.Http;

namespace AlaskaLauncher;
public partial class MainWindow
{
    string? staged;
    WrapPanel? homeUpdate, updateControls;
    LauncherUpdate? available;
    string? updateStatus;
    static string SourceFile => Path.Combine(AppContext.BaseDirectory, "update-source.txt");
    static string UpdateHelperFile => Path.Combine(AppContext.BaseDirectory, "AlaskaLauncher.Updater.exe");
    bool checking, downloadingUpdate;
    int updatePercent;
    string? updateReadyPath, updateReadyVersion;

    static bool IsPortableInstall => File.Exists(Path.Combine(AppContext.BaseDirectory, "portable.flag"));

    static bool IsInstalledCopy
    {
        get
        {
            try
            {
                using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\AlaskaLauncher");
                if (key?.GetValue("InstallDir") is not string dir || string.IsNullOrWhiteSpace(dir)) return false;
                static string Normalize(string path) => Path.GetFullPath(path)
                    .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                return Normalize(dir).Equals(Normalize(AppContext.BaseDirectory), StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or ArgumentException)
            {
                return false;
            }
        }
    }

    bool CanInstallLauncherUpdate => !IsPortableInstall && IsInstalledCopy && File.Exists(UpdateHelperFile);

    static string UpdateSource
    {
        get
        {
            try
            {
                if (File.Exists(SourceFile))
                {
                    var source = File.ReadAllText(SourceFile).Trim();
                    if (source.Length > 0) return source;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            return LauncherUpdate.DefaultFeedUrl;
        }
    }

    void OnFirstRender(object? sender, EventArgs e)
    {
        ContentRendered -= OnFirstRender;
        EnsureOfficialBundle("LarpCity");
        EnsureOfficialBundle("Vodka");
        foreach (var key in ManagedRunners.Keys)
        {
            var folder = ManagedRunners.Folder(Root, key);
            if (ManagedRunners.Installed(Root, key) && !folder.Equals(Runner, StringComparison.OrdinalIgnoreCase))
                EnsureOfficialBundle("LarpCity", folder);
        }
#if !VISUAL_CHECK
        EnsureVehicleProjects();
        if (p.CheckLauncherUpdates) CheckLauncher();
#endif
    }

    void EnsureVehicleProjects()
    {
        try
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var archive = Path.Combine(AppContext.BaseDirectory, VehicleForgeLocal.PackageName);
            if (!File.Exists(archive)) throw new FileNotFoundException("Bundled vehicle source archive missing.", archive);
            if (VehicleForgeLocal.Ensure(local, archive))
                Log("GeroMod6 Vehicle Forge source projects installed or updated: " + VehicleForgeLocal.InstallFolder(local), ConsoleLevel.Info);
            int sources = VehicleForgeLocal.SourceCount(local), indexed = VehicleForgeLocal.IndexedCount(local);
            if (indexed < VehicleForgeLocal.BundledModels.Length)
                Log($"GeroMod6 custom vehicles: {sources}/2 source projects, {indexed}/2 native model keys. Source projects must be compiled and registered by a compatible Vehicle Forge runtime.", ConsoleLevel.Warn);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Log("GeroMod6 Vehicle Forge source projects could not be installed: " + ex.Message, ConsoleLevel.Warn);
        }
    }

    async void CheckLauncher(string? localFile = null)
    {
        if (checking) return;
        checking = true;
        updateStatus = "Checking for updates…";
        RefreshUpdateControls();
        try
        {
            var current = Version.Parse(ReleaseLine.Current);
            LauncherUpdate? found;
            if (localFile != null)
            {
                found = LauncherUpdate.Parse(await File.ReadAllTextAsync(localFile), current);
            }
            else
            {
                var source = UpdateSource;
                if (LauncherUpdate.IsHttps(source))
                    found = await LauncherUpdate.CheckAsync(source, current);
                else if (File.Exists(source))
                    found = LauncherUpdate.Parse(await File.ReadAllTextAsync(source), current);
                else
                    throw new InvalidDataException("Invalid update source.");
            }
            available = found;
            if (found == null)
            {
                updateReadyPath = updateReadyVersion = null;
                updateStatus = "No newer stable release found.";
            }
            else
            {
                updateStatus = null;
                if (updateReadyVersion != found.Version)
                {
                    updateReadyPath = null;
                    updateReadyVersion = null;
                }
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException
            or IOException or InvalidDataException or UnauthorizedAccessException)
        {
            updateStatus = "Update check failed. Check your connection and update source.";
            Log("Launcher update check failed: " + ex.Message, ConsoleLevel.Warn);
        }
        finally
        {
            checking = false;
            RefreshUpdateControls();
        }
        if (available is { } item && CanInstallLauncherUpdate)
            BeginDownload(item);
    }

    async void BeginDownload(LauncherUpdate item)
    {
        if (downloadingUpdate || !CanInstallLauncherUpdate) return;
        if (available is null || available.Version != item.Version) return;
        downloadingUpdate = true;
        updatePercent = 0;
        updateStatus = null;
        RefreshUpdateControls();
        var ready = false;
        try
        {
            var progress = new Progress<int>(value =>
            {
                updatePercent = value;
                RefreshUpdateControls();
            });
            var path = await LauncherUpdateDownloader.DownloadAsync(item, Root, progress);
            updateReadyPath = path;
            updateReadyVersion = item.Version;
            ready = true;
            Log("Launcher update " + item.Version + " downloaded and verified.", ConsoleLevel.Info);
        }
        catch (Exception ex)
        {
            updateStatus = "Update download failed.";
            Log("Launcher update download failed: " + ex.Message, ConsoleLevel.Warn);
        }
        finally
        {
            downloadingUpdate = false;
            RefreshUpdateControls();
        }
        if (ready) AutoInstallReadyUpdate(item);
    }

    void AutoInstallReadyUpdate(LauncherUpdate item)
    {
        if (!UpdateIsReady(item) || !CanInstallLauncherUpdate || busy || playing) return;
        try { Idle(); }
        catch (IOException) { return; }
        InstallUpdate(item);
    }

    void AddUpdateActions(WrapPanel target, LauncherUpdate item)
    {
        if (CanInstallLauncherUpdate)
        {
            if (UpdateIsReady(item))
                target.Children.Add(Btn(T("Restart and update") + "   ·   v" + item.Version, () => InstallUpdate(item), true));
            else if (downloadingUpdate)
                target.Children.Add(Txt(string.Format(T("Downloading update… {0}%"), updatePercent), 13, "Soft"));
            else
                target.Children.Add(Btn(T("Update available") + "   ·   v" + item.Version, () => BeginDownload(item), true));
        }
        else
        {
            var url = IsPortableInstall ? item.Portable?.Url ?? item.Installer?.Url : item.Installer?.Url;
            if (!string.IsNullOrWhiteSpace(url))
                target.Children.Add(Btn(T("Update available") + "   ·   v" + item.Version, () => Open(url), true));
        }
        if (!string.IsNullOrWhiteSpace(item.NotesUrl))
            target.Children.Add(Btn(T("Release notes"), () => Open(item.NotesUrl)));
    }

    void RefreshUpdateControls()
    {
        homeUpdate?.Children.Clear();
        updateControls?.Children.Clear();
        if (updateControls != null)
        {
            var check = Btn(T("Check for updates"), () => CheckLauncher());
            check.IsEnabled = !checking && !downloadingUpdate;
            updateControls.Children.Add(check);
            if (updateStatus != null) updateControls.Children.Add(Txt(T(updateStatus), 13, "Soft"));
        }
        if (available is not { } item) return;
        if (homeUpdate != null) AddUpdateActions(homeUpdate, item);
        if (updateControls != null) AddUpdateActions(updateControls, item);
    }

    bool UpdateIsReady(LauncherUpdate item) =>
        updateReadyVersion == item.Version && updateReadyPath != null && File.Exists(updateReadyPath);

    void InstallUpdate(LauncherUpdate item)
    {
        try
        {
            Edit();
            if (!CanInstallLauncherUpdate) throw new IOException(T("Automatic update is not available for this copy."));
            if (!UpdateIsReady(item)) throw new IOException(T("Update is not downloaded yet."));
            StartUpdateHelper(item);
            Close();
        }
        catch (Exception ex) { Error(ex); }
    }

    void StartUpdateHelper(LauncherUpdate item)
    {
        var helperDirectory = Path.Combine(Root, "updates", item.Number.ToString());
        Directory.CreateDirectory(helperDirectory);
        var helper = Path.Combine(helperDirectory, "AlaskaLauncher.Updater.exe");
        File.Copy(UpdateHelperFile, helper, true);
        var installDir = Path.GetFullPath(AppContext.BaseDirectory)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var launcher = Path.Combine(installDir, "Launcher.exe");
        if (!File.Exists(launcher)) launcher = Path.Combine(installDir, "AlaskaLauncher.exe");
        var log = Path.Combine(Root, "logs", "updater.log");
        var args = string.Join(" ",
            "--pid " + Environment.ProcessId,
            "--setup " + Quote(updateReadyPath!),
            "--install-dir " + Quote(installDir),
            "--launcher " + Quote(launcher),
            "--version " + Quote(item.Version),
            "--sha256 " + Quote(item.InstallerFile.Sha256),
            "--log " + Quote(log));
        var start = new ProcessStartInfo(helper) { UseShellExecute = true, Arguments = args, WorkingDirectory = helperDirectory };
        var helperProcess = Process.Start(start) ?? throw new IOException("Could not start the updater.");
        Log("Launcher update " + item.Version + " handed to the updater. PID " + helperProcess.Id, ConsoleLevel.Info);
    }

    static string Quote(string value) => "\"" + value.Replace("\"", "\\\"") + "\"";

    void Updates()
    {
        var file = Path.Combine(AppContext.BaseDirectory, "trusted-release.json");
        if (!File.Exists(file) || IsPortableInstall)
        {
            return;
        }
        LocalRelease? release;
        try
        {
            release = JsonSerializer.Deserialize<LocalRelease>(File.ReadAllText(file));
            if (release == null || !Version.TryParse(release.Version, out var number) ||
                release.Sha256 is not { Length: 64 } hash || !hash.All(Uri.IsHexDigit))
                throw new JsonException();
            if (!ReleaseLine.Accepts(number)) return;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            Add(Txt(T("Invalid or unreadable trusted-release.json")));
            return;
        }
        Add(Card(Label("AlaskaLauncher   /   " + release.Version), Txt(release.Notes),
            Btn(T("Verify and stage local ZIP"), () =>
            {
                if (Pick("ZIP|*.zip") is { } path) TaskRun("AlaskaLauncher", async token => staged = await Task.Run(() => release.Stage(path, Path.Combine(Root, "updates"), token), token));
            })));
        if (staged != null) Add(Txt(staged), Btn(T("Restart in new version"), () =>
        {
            Edit(); Save();
            if (!Ask(staged + " ?")) return;
            Process.Start(new ProcessStartInfo(staged) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(staged)!, ArgumentList = { "--after", Environment.ProcessId.ToString() } });
            Close();
        }));
    }
}
