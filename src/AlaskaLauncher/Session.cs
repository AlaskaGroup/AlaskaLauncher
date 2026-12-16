using System.Text.RegularExpressions;

namespace AlaskaLauncher;

public partial class MainWindow
{
    static string OptionsPath => Path.Combine(Root, "config", "launch-options.json");
    static RunnerLaunchOptions Options() => File.Exists(OptionsPath) ?
        JsonSerializer.Deserialize<RunnerLaunchOptions>(File.ReadAllText(OptionsPath)) ?? new() : new();

    void LaunchEditor()
    {
        var o = Options();
        var args = new TextBox { Text = o.ExtraArgs, MaxLength = 2048 };
        var env = new TextBox
        {
            Text = string.Join("\n", o.Env.Select(pair => pair.Key + "=" + pair.Value)),
            AcceptsReturn = true,
            MinHeight = 82,
            MaxHeight = 220,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        Add(Card(Label("LarpCity    /    " + T("Extra arguments")), args,
            Txt(T("Environment variables · one NAME=value per line. Never enter secrets.")), env,
            Row(Btn(T("Save"), () =>
            {
                var values = LaunchOptionsService.ParseEnv(env.Text, out var errors);
                if (errors.Count != 0) throw new ArgumentException(string.Join("\n", errors));
                if (values.Keys.Any(k => Regex.IsMatch(k, @"TOKEN|PASSWORD|SECRET|API_KEY", RegexOptions.IgnoreCase))) throw new ArgumentException(T("Local settings only."));
                Preferences.Write(OptionsPath, new RunnerLaunchOptions { Env = values, ExtraArgs = args.Text }); Go(page);
            }, true), Btn(T("Clear"), () => { args.Clear(); env.Clear(); }))));
    }
    void Configure(ProcessStartInfo start, string console)
    {
        var opts = Options();
        var env = start.Environment;
        foreach (var folder in new[] { "cache", "data", "logs", "mods" }) Directory.CreateDirectory(Path.Combine(Runner, folder));
        env["LARP_DATA_DIR"] = Path.Combine(Runner, "data");
        env["LARP_CACHE_DIR"] = Path.Combine(Runner, "cache");
        env["LARP_DLSS_PATH"] = Path.Combine(Runner, "bin", "dlss");
        env["LARP_FSR_PATH"] = Path.Combine(Runner, "bin", "fsr");
        env["LARP_SHADER_REPLACE"] = Path.Combine(Runner, "bin", "shader-replace");
        env["LARP_CONTROLS_INI"] = ControlsFile;
        var options = Read(Path.Combine(Runner, "options.ini"));
        var arguments = $"run \"{GameExe}\" --console {console} --execute";
        if (int.TryParse(options.LastOrDefault(r => r.Key == "stream_budget")?.Value, out var mb) && mb is >= 1 and <= 1048576)
            arguments += " --stream-budget " + mb;
        if (int.TryParse(options.LastOrDefault(r => r.Key == "frame_rate")?.Value, out var fps) && fps is >= 1 and <= 1000)
            env["LARP_FRAME_RATE"] = fps.ToString();
        start.Arguments = LaunchOptionsService.ComposeArgs(arguments, opts);
        LaunchOptionsService.Apply(env, LaunchOptionsService.ResolveEnv(opts, Runner, p.Game, GameExe, Notice));
        env["LARP_GAME_DIR"] = p.Game;
        if (p.Safe) env["LARP_NO_MODS"] = "1";
        foreach (var pair in new LarpCityHdr(p.Hdr).Environment()) env[pair.Key] = pair.Value;
    }
    async Task MonitorSession(Process process, Window logo)
    {
        var port = ActivePort;
        var saves = PortSavesPath(port);
        var exit = process.WaitForExitAsync();
        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var caption = GameCaption.Watch(process, exit, ready);
        await Task.WhenAny(exit, Task.WhenAll(Task.Delay(1200), ready.Task), Task.Delay(15000));
        if (logo.IsVisible) logo.Close();
        while (!exit.IsCompleted)
        {
            await Task.WhenAny(exit, Task.Delay(TimeSpan.FromMinutes(Math.Clamp(p.Minutes, 1, 120))));
            if (!exit.IsCompleted && p.AutoSave)
            {
                try
                {
                    if (Directory.Exists(saves) && SaveScanner.Scan(saves).HasSaves)
                        await Task.Run(() => Backup(false, port));
                }
                catch (Exception ex) { Notice(ex.Message); }
            }
        }
        await Task.WhenAll(exit, caption);
    }
    void LogView(string file)
    {
        using var input = File.Open(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        input.Position = Math.Max(0, input.Length - 1024 * 1024);
        using var reader = new StreamReader(input);
        var text = LogExport.Preview(reader.ReadToEnd(), p.Game, Root, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
        text = Regex.Replace(text, @"(?im)^.*(?:token|secret|password|authorization|api[_-]?key).*$", "[redacted]");
        var log = new TextBox { FontFamily = new("Consolas"), IsReadOnly = true, Text = text, Height = 440, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto };
        var search = new TextBox { Width = 240 };
        search.TextChanged += (_, _) => log.Text = string.Join("\n", text.Split('\n').Where(l => l.Contains(search.Text, StringComparison.OrdinalIgnoreCase)));
        var dialog = new Window { Owner = this, Width = 900, Height = 590, Background = B("Ground"), Title = Path.GetFileName(file) };
        dialog.Content = Card(Row(search, Btn(T("Copy"), () => Clipboard.SetText(log.Text)), Btn(T("Export"), () =>
        {
            var d = new SaveFileDialog { FileName = "support.txt", Filter = "Text|*.txt" };
            if (d.ShowDialog() == true) LogExport.Save(d.FileName, log.Text);
        }), Btn(T("Folder"), () => Open(Path.GetDirectoryName(file)!))), log);
        dialog.ShowDialog();
    }
}
