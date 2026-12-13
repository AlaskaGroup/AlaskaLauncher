namespace MelonLauncher;
public partial class MainWindow
{
    string? staged;
    void Updates()
    {
        var file = Path.Combine(AppContext.BaseDirectory, "trusted-release.json");
        if (!File.Exists(file) || File.Exists(Path.Combine(AppContext.BaseDirectory, "portable.flag")))
        {
            Add(Txt(T("Manual updates · no active release provider"), 14, "Soft")); return;
        }
        var release = JsonSerializer.Deserialize<LocalRelease>(File.ReadAllText(file)) ?? throw new InvalidDataException(file);
        if (!ReleaseLine.Accepts(release.Number)) return;
        Add(Card(Label("MelonLauncher   /   " + release.Version), Txt(release.Notes),
            Btn(T("Verify and stage local ZIP"), () =>
            {
                if (Pick("ZIP|*.zip") is { } path) TaskRun("MelonLauncher", async token => staged = await Task.Run(() => release.Stage(path, Path.Combine(Root, "updates"), token), token));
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
