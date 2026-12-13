using System.Windows.Shapes;
using Path = System.IO.Path;

namespace MelonLauncher;

public partial class MainWindow
{
    readonly FrameReport?[] samples = new FrameReport?[2];
    string runtime = "";
    string awards = "";
    string[] photos = [];
    string[] found = [];
    void Benchmark()
    {
        Add(Label(T("Performance   /   PresentMon", "Teljesítmény   /   PresentMon")));
        var actions = Row();
        foreach (var index in new[] { 0, 1 })
        {
            var name = index == 0 ? "A" : "B";
            actions.Children.Add(Btn("CSV   " + name, () =>
            {
                if (Pick("PresentMon|*.csv") is { } path)
                    TaskRun("PresentMon", async token => samples[index] = await Task.Run(() => FrameReport.ReadFile(path, token), token));
            }));
            foreach (var target in FrameCapture.Find("LarpCity", Exe))
                actions.Children.Add(Btn($"{name}   /   30 s   /   PID {target.Pid}", () =>
                {
                    if (Pick("PresentMon|PresentMon*.exe") is { } tool && Ask(T("Run this trusted PresentMon binary?", "Futtatod ezt a megbízható PresentMon programot?") + "\n" + tool))
                        TaskRun("PresentMon", async token => samples[index] = await FrameCapture.RunAsync(tool, target, 30, token), true);
                }));
            if (samples[index] is not { } f) continue;
            Polyline line = new() { Stroke = B(index == 0 ? "Mint" : "Info"), StrokeThickness = 2, Height = 88, Stretch = Stretch.Fill };
            for (int i = 0; i < f.PeakFrameTimes.Length; i++) line.Points.Add(new(i, -f.PeakFrameTimes[i]));
            Add(Card(Label($"{name}   /   {f.Seconds:F1} s"),
                Txt($"FPS    {f.AverageFps:N1}       1%    {f.Low1Fps:N1}       0.1%    {f.Low01Fps:N1}", 20, "Ink", true),
                Txt($"ms     P50   {f.MedianMs:N2}     P95   {f.P95Ms:N2}     P99   {f.P99Ms:N2}     Max   {f.MaxMs:N2}", 14, "Soft"), line));
        }
        if (samples.Any(x => x != null)) actions.Children.Add(Btn("JSON", () =>
        {
            var dialog = new SaveFileDialog { FileName = "frames.json", Filter = "JSON|*.json" };
            if (dialog.ShowDialog() == true) File.WriteAllText(dialog.FileName, FrameReport.Export(samples[0], samples[1]));
        }));
        Add(actions);
    }
    void Diagnostics()
    {
        Benchmark();
        if (!Installed) return;
        var storage = Path.Combine(Data, "storage");
        Add(Card(Label(T("Runtime   /   reference hashes", "Futtatókörnyezet   /   referenciaértékek")),
            Txt(T("Other releases may use different libraries.", "Más verziók eltérő könyvtárakat használhatnak."), 13, "Soft"),
            Btn("SHA-256", () => TaskRun("SHA-256", async token =>
            {
                var result = await RuntimeCheck.VerifyAsync(RuntimeCheck.Manifest()["larpcity"], Path.Combine(Runner, "bin"));
                runtime = string.Join("    ·    ", result.Components.Select(c => $"{c.Name}   {c.Ok}/{c.Total}"));
            })), Txt(runtime)),
            Card(Label(T("Achievements", "Eredmények")), Btn(T("Read progress", "Beolvasás"), () => TaskRun("LarpCity", async token =>
            {
                var data = await Task.Run(() => LarpAchievements.Read(Path.Combine(Runner, "data"), token), token);
                awards = string.Join("     ", data.Titles.SelectMany(t => t.Entries.Select(e => $"#{e.Id}   {e.Percent}%")));
            })), Txt(awards)));
        if (!Directory.Exists(storage)) return;
        Add(Btn(T("Load phone photos", "Telefonos fotók betöltése"), () => TaskRun("LarpCity", async token => photos = await Task.Run(() => LarpPhotos.List(storage, token), token))));
        var row = Row();
        foreach (var name in photos) row.Children.Add(Btn(name, () =>
        {
            var bitmap = LarpPhotos.Preview(storage, name);
            var view = new Window { Owner = this, Width = 820, Height = 580, Background = B("Ground"), Title = name };
            view.Content = Stack(new Image { Source = bitmap, Height = 450 }, Btn("PNG", () =>
            {
                var d = new SaveFileDialog { FileName = name + ".png", Filter = "PNG|*.png" };
                if (d.ShowDialog() == true) LarpPhotos.ExportPng(bitmap, d.FileName);
            }));
            view.ShowDialog();
        }));
        Add(row);
    }
}
