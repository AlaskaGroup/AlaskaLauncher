namespace AlaskaLauncher;
public partial class MainWindow
{
    string? staged;
    WrapPanel? homeUpdate, updateControls;
    LauncherUpdate? available;
    string? updateStatus;
    static string SourceFile => Path.Combine(AppContext.BaseDirectory, "update-source.txt");
    bool checking;

    void OnFirstRender(object? sender, EventArgs e)
    {
        ContentRendered -= OnFirstRender;
        if (p.CheckLauncherUpdates && File.Exists(SourceFile)) CheckLauncher();
    }

    async void CheckLauncher(string? localFile = null)
    {
        if (checking) return;
        checking = true;
        updateStatus = "Checking for updates…";
        RefreshUpdateControls();
        try
        {
            available = localFile != null
                ? LauncherUpdate.Parse(await File.ReadAllTextAsync(localFile))
                : await LauncherUpdate.CheckAsync((await File.ReadAllTextAsync(SourceFile)).Trim());
            updateStatus = available == null ? "No newer stable release found." : null;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or OperationCanceledException or JsonException or IOException or InvalidDataException or UnauthorizedAccessException)
        {
            updateStatus = "Update check failed. Check your connection and update source.";
        }
        finally
        {
            checking = false;
            RefreshUpdateControls();
        }
    }

    void RefreshUpdateControls()
    {
        homeUpdate?.Children.Clear();
        updateControls?.Children.Clear();
        if (updateControls != null)
        {
            bool online = File.Exists(SourceFile);
            if (!online && updateStatus == null && available == null)
                updateControls.Children.Add(Txt(T("No update source configured."),13,"Soft"));
            var check = Btn(T(online ? "Check for updates" : "Check local JSON"), () =>
            {
                if (online) CheckLauncher();
                else if (Pick("JSON|*.json") is { } path) CheckLauncher(path);
            });
            check.IsEnabled = !checking;
            updateControls.Children.Add(check);
            if (updateStatus != null) updateControls.Children.Add(Txt(T(updateStatus),13,"Soft"));
        }
        if (available is not { } item) return;
        var target = homeUpdate ?? updateControls;
        target?.Children.Add(Btn(T("Update available") + "   ·   AlaskaLauncher v" + item.Version + "   ↗",
            () => Open(new Uri(item.Url).AbsoluteUri), true));
    }

    void Updates()
    {
        var file = Path.Combine(AppContext.BaseDirectory, "trusted-release.json");
        if (!File.Exists(file) || File.Exists(Path.Combine(AppContext.BaseDirectory, "portable.flag")))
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
