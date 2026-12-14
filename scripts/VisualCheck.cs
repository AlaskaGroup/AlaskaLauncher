using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace AlaskaLauncher;

// Only compiled into the isolated Windows test build. No game or mod code is executed.
public partial class MainWindow
{
    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint="GetWindowTextW", CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
    static extern int ReadCaption(nint handle, System.Text.StringBuilder text, int length);
    static string Output(string name) => Path.Combine(Environment.CurrentDirectory, "artifacts", name);
    partial void TestFailure(Exception error)
    {
        File.WriteAllText(Output("failure.txt"), error.ToString());
        Environment.Exit(1);
    }

    static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T item) yield return item;
            foreach (var nested in Descendants<T>(child)) yield return nested;
        }
    }

    async Task VerifyDiscordPanel()
    {
        if (Descendants<TextBox>(Body).Any(t =>
            System.Windows.Automation.AutomationProperties.GetName(t) == "Discord Application ID"))
            throw new InvalidOperationException("Discord identity must not be editable");
        var toggle = Descendants<Button>(Body).Single(b =>
            System.Windows.Automation.AutomationProperties.GetName(b) == "Discord Rich Presence");
        if (!toggle.IsEnabled || discord.Status != DiscordStatus.Off || p.DiscordEnabled)
            throw new InvalidOperationException("Discord privacy switch unavailable or ignored");
        Viewport.ScrollToVerticalOffset(toggle.TranslatePoint(new Point(), Body).Y - 60);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
    }

    partial void InstallFixture()
    {
        Dispatcher.UnhandledException += (_, e) => TestFailure(e.Exception);
        p.DiscordEnabled = false;
        p.CheckLauncherUpdates = false;
        p.Folder = Output("fixture");
        Directory.CreateDirectory(Path.GetDirectoryName(Exe)!);
        File.WriteAllText(Exe, "");
        File.WriteAllText(Path.Combine(Runner,"BUILD.txt"), "LarpCity Windows NVIDIA");
        Directory.CreateDirectory(Data);
        File.WriteAllText(Path.Combine(Data,"settings.ini"),
            "[picture]\nresolution=1920x1080\nupscaler_mode=balanced\nmotion_blur=off\ntexture_detail=full\ngamma=15\nsync_interval=1\nexposure=default");
        bool capture = Environment.GetEnvironmentVariable("ALASKA_CAPTURE_HOME") == "1";
        if (!capture)
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Output("catalog.json")));
            feed = PortwatchCatalog.Parse(doc.RootElement,default);
        }
        Loaded += (_,_) => Dispatcher.InvokeAsync(async () =>
        {
            try
            {
                // Verify a secondary game window without relying on MainWindowHandle.
                using (var fixture = Process.GetCurrentProcess())
                {
                    var game = new Window { Owner=this, Width=220, Height=80, ShowInTaskbar=false };
                    game.Show();
                    foreach (var legacy in new[]{"Americas","Americans","Americas Launcher"})
                    {
                        game.Title = legacy + " | LarpCity 60 fps";
                        await Task.Run(() => GameCaption.Refresh(fixture));
                        var title = new System.Text.StringBuilder(100);
                        ReadCaption(new System.Windows.Interop.WindowInteropHelper(game).Handle, title, title.Capacity);
                        if (title.ToString() != "AlaskaLauncher | LarpCity 60 fps")
                            throw new InvalidOperationException("Caption not updated");
                    }
                    game.Close();
                }
                if (capture)
                {
                    foreach (bool startup in new[]{true,false})
                    {
                        var logo = new LoadingWindow(startup) { Owner=this };
                        logo.Show();
                        await Task.Delay(1300);
                        var bitmap = new RenderTargetBitmap((int)logo.Width,(int)logo.Height,96,96,PixelFormats.Pbgra32);
                        bitmap.Render((Visual)logo.Content);
                        var encoder = new PngBitmapEncoder();
                        encoder.Frames.Add(BitmapFrame.Create(bitmap));
                        using var output = File.Create(Output(startup ? "Startup.png" : "GameLogo.png"));
                        encoder.Save(output);
                        logo.Close();
                    }
                }
                // Keep WPF connected to a presentation source without clipping to the hosted monitor.
                Content = null;
                Content = new Viewbox { Child = Shell, Stretch = Stretch.Uniform };
                var seen = new HashSet<string>();
                foreach (var language in capture ? new[]{"hu"} : new[]{"en","de","hu"})
                {
                    p.Language = language;
                    var warning = ErrorWindow(new MissingModFileException("Example Mod","scripts/Example.dll"));
                    warning.Show();
                    await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                    warning.UpdateLayout();
                    if (!Descendants<TextBlock>(warning).Any(t => t.Text == "scripts/Example.dll") ||
                        !Descendants<Button>(warning).Any(b => Equals(b.Content,T("Mod manager"))))
                        throw new InvalidOperationException("Missing mod dialog content");
                    if (capture)
                    {
                        var panel = (FrameworkElement)warning.Content;
                        panel.Measure(new Size(500, double.PositiveInfinity));
                        panel.Arrange(new Rect(0,0,500,panel.DesiredSize.Height));
                        panel.UpdateLayout();
                        var image = new RenderTargetBitmap(500,(int)Math.Ceiling(panel.ActualHeight),96,96,PixelFormats.Pbgra32);
                        image.Render(panel);
                        var png = new PngBitmapEncoder();
                        png.Frames.Add(BitmapFrame.Create(image));
                        using var output = File.Create(Output("ModWarning.png"));
                        png.Save(output);
                    }
                    warning.Close();
                    Shell.Width = language == "de" ? 1100 : 1600; Shell.Height = language == "de" ? 700 : 900;
                    foreach (var route in capture ? new[]{"Home","Settings","Launch","Multiplayer"} : new[]{"Game","Mods","Notes","Home","Settings","Saves","Launch","Tools","Discord","Multiplayer","Compact"})
                    {
                        p.Compact = route == "Compact";
                        p.Folder = Output(route is "Home" or "Launch" ? "empty-fixture" : "fixture");
                        Go(route switch { "Compact" => "Home", "Notes" => "Changelog", "Discord" => "Settings", _ => route });
                        if (Nav.Children.OfType<Button>().Count() != 10)
                            throw new InvalidOperationException("Unexpected navigation count");
                        if (route == "Mods" && !Descendants<Button>(Body).Any(b => Equals(b.Content,T("Delete"))))
                            throw new InvalidOperationException("Missing mod actions");
                        if (route == "Saves" && Descendants<TextBlock>(Body).Count(t=>t.Text==T("Empty slot")) != 16)
                            throw new InvalidOperationException("Missing empty save slots");
                        if (route == "Notes")
                        {
                            var notes = Notes("## LarpCity v1.3.1\n\n> - **Windows** with `FULL.zip`\n> - *Linux*\n\n### Shader cache impact\n\n- **From 1.3.0** update [here](https://github.com/larpcity/larp).");
                            Add(Card(notes));
                            ((Button)notes.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        }
                        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                        Shell.UpdateLayout();
                        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                        if (route is "Home" or "Launch")
                        {
                            var buttons = Descendants<Button>(Body).Select(System.Windows.Automation.AutomationProperties.GetName).ToArray();
                            foreach (var key in ManagedRunners.Keys)
                                if (!buttons.Contains(T("Install")+" · "+key))
                                    throw new InvalidOperationException("Missing install button for "+key);
                        }
                        if (Shell.ActualWidth != Shell.Width || Shell.ActualHeight != Shell.Height ||
                            Nav.Children.Count == 0 || Body.Children.Count == 0 || Body.ActualHeight == 0)
                            throw new InvalidOperationException($"Unexpected layout {route} {language} {Shell.RenderSize}");
                        if (route == "Settings")
                            foreach (var tab in SideMenu.Children.OfType<Button>().Take(6).Reverse())
                                tab.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        if (route == "Settings") Viewport.ScrollToTop();
                        if (route == "Discord") await VerifyDiscordPanel();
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
