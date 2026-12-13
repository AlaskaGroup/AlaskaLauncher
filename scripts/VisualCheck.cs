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
        Directory.CreateDirectory(Data);
        File.WriteAllText(Path.Combine(Data,"settings.ini"),
            "[picture]\nresolution=1920x1080\nupscaler_mode=balanced\nmotion_blur=off\ntexture_detail=full\ngamma=15\nsync_interval=1\nexposure=default");
        using var doc = JsonDocument.Parse(File.ReadAllText(Output("catalog.json")));
        feed = PortwatchCatalog.Parse(doc.RootElement,default);
        Loaded += (_,_) => Dispatcher.InvokeAsync(async () =>
        {
            try
            {
                // Render offscreen so the hosted monitor cannot clip 1600x900 fixtures.
                Content = null;
                foreach (var language in new[]{"en","de","hu"})
                {
                    p.Language = language;
                    Shell.Width = language == "de" ? 1100 : 1600; Shell.Height = language == "de" ? 700 : 900;
                    foreach (var route in new[]{"Game","Mods","Notes","Home"})
                    {
                        Go(route == "Notes" ? "Versions" : route);
                        if (route == "Notes")
                        {
                            var notes = Notes("## LarpCity v1.3.1\n\n> - **Windows** with `FULL.zip`\n> - *Linux*\n\n### Shader cache impact\n\n- **From 1.3.0** update [here](https://github.com/larpcity/larp).");
                            Add(Card(notes));
                            ((Button)notes.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        }
                        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                        var size = new Size(Shell.Width, Shell.Height);
                        Shell.Measure(size);
                        Shell.Arrange(new Rect(size));
                        Shell.UpdateLayout();
                        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                        Shell.UpdateLayout();
                        var bmp = new RenderTargetBitmap((int)Shell.ActualWidth,(int)Shell.ActualHeight,96,96,PixelFormats.Pbgra32);
                        bmp.Render(Shell);
                        var jpg = new JpegBitmapEncoder { QualityLevel = 91 };
                        jpg.Frames.Add(BitmapFrame.Create(bmp));
                        using var stream = File.Create(Output($"{route}-{language}.jpg"));
                        jpg.Save(stream);
                    }
                }
                Environment.Exit(0);
            }
            catch(Exception e) { TestFailure(e); }
        });
    }
}
