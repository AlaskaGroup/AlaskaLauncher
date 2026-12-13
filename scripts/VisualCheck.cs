using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace MelonLauncher;

// Only compiled into the isolated Windows test build. No game or mod code is executed.
public partial class MainWindow
{
    static string Output(string name) => Path.Combine(Environment.CurrentDirectory, "artifacts", name);
    partial void TestFailure(Exception error)
    {
        File.WriteAllText(Output("failure.txt"), error.ToString());
        Environment.Exit(1);
    }

    partial void InstallFixture()
    {
        Dispatcher.UnhandledException += (_, e) => TestFailure(e.Exception);
        p.Folder = Output("fixture");
        Directory.CreateDirectory(Path.GetDirectoryName(Exe)!);
        File.WriteAllText(Exe, "");
        File.WriteAllText(Path.Combine(Runner,"BUILD.txt"), "LarpCity Windows NVIDIA");
        Directory.CreateDirectory(Data);
        File.WriteAllText(Path.Combine(Data,"settings.ini"),
            "[picture]\nresolution=1920x1080\nupscaler_mode=balanced\nmotion_blur=off\ntexture_detail=full\ngamma=15\nsync_interval=1\nexposure=default");
        using var doc = JsonDocument.Parse(File.ReadAllText(Output("catalog.json")));
        feed = PortwatchCatalog.Parse(doc.RootElement,default);
        Loaded += (_,_) => Dispatcher.InvokeAsync(async () =>
        {
            try
            {
                // Keep WPF connected to a presentation source without clipping to the hosted monitor.
                Content = null;
                Content = new Viewbox { Child = Shell, Stretch = Stretch.Uniform };
                var seen = new HashSet<string>();
                foreach (var language in new[]{"en","de","hu"})
                {
                    p.Language = language;
                    Shell.Width = language == "de" ? 1100 : 1600; Shell.Height = language == "de" ? 700 : 900;
                    foreach (var route in new[]{"Game","Mods","Notes","Home","Settings","Folders","Saves","Launch","Catalog"})
                    {
                        Go(route == "Notes" ? "Versions" : route);
                        if (route == "Notes")
                        {
                            var notes = Notes("## LarpCity v1.3.1\n\n> - **Windows** with `FULL.zip`\n> - *Linux*\n\n### Shader cache impact\n\n- **From 1.3.0** update [here](https://github.com/larpcity/larp).");
                            Add(Card(notes));
                            ((Button)notes.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        }
                        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                        Shell.UpdateLayout();
                        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                        if (Shell.ActualWidth != Shell.Width || Shell.ActualHeight != Shell.Height ||
                            Nav.Children.Count == 0 || Body.Children.Count == 0 || Body.ActualHeight == 0)
                            throw new InvalidOperationException($"Unexpected layout {route} {language} {Shell.RenderSize}");
                        var bmp = new RenderTargetBitmap((int)Shell.ActualWidth,(int)Shell.ActualHeight,96,96,PixelFormats.Pbgra32);
                        bmp.Render(Shell);
                        var jpg = new JpegBitmapEncoder { QualityLevel = 91 };
                        jpg.Frames.Add(BitmapFrame.Create(bmp));
                        using var stream = new MemoryStream();
                        jpg.Save(stream);
                        var bytes = stream.ToArray();
                        if (!seen.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes))))
                            throw new InvalidOperationException($"Duplicate render {route} {language}");
                        File.WriteAllBytes(Output($"{route}-{language}.jpg"), bytes);
                    }
                }
                Environment.Exit(0);
            }
            catch(Exception e) { TestFailure(e); }
        });
    }
}
