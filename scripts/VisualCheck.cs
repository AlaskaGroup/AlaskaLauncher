using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace AlaskaLauncher;

// Only compiled into the isolated Windows test build. No game or mod code is executed.
public partial class MainWindow
{
    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint="GetWindowTextW", CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
    static extern int ReadCaption(nint handle, System.Text.StringBuilder text, int length);
    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint="SendMessageW")]
    static extern nint ReadIcon(nint window, uint message, nuint kind, nint data);
    static readonly string OutputRoot = Environment.GetEnvironmentVariable("ALASKA_VISUAL_DIR")
        ?? (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true"
            ? Path.Combine(Environment.CurrentDirectory, "artifacts")
            : Path.Combine(Path.GetTempPath(), "alaska-visual"));
    static string Output(string name)
    {
        Directory.CreateDirectory(OutputRoot);
        return Path.Combine(OutputRoot, name);
    }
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
        if (ClassifyOutput("2026-12-16T15:04:19.276526Z INFO larp_gpu::host: 0 errors, 0 failures") != ConsoleLevel.Info ||
            ClassifyOutput("2026-12-16T15:04:27.000000Z WARN larp_gpu::descriptor::host: null slot") != ConsoleLevel.Warn ||
            ClassifyOutput("2026-12-16T15:04:32.000000Z ERROR larp::run: boom") != ConsoleLevel.Error ||
            ClassifyOutput("bound libhttpclient.gdk.dll: 27 hle, 171 host, 0 title, 0 missing") != ConsoleLevel.Info)
            throw new InvalidOperationException("Output console level classification failed");
        p.DiscordEnabled = false;
        p.CheckLauncherUpdates = false;
        p.SelectedPort = "LarpCity";
        foreach (var port in PortKeys)
        {
            portChecked[port]=DateTime.UtcNow;
            portQueries[port]=Task.FromResult<Release?>(new Release(port switch { "Vodka"=>"v0.7.5", "Victory"=>"v2.4.0", _=>"v1.3.1" },false,DateTime.UtcNow,null,[]));
        }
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
            var examples=new[]{"City Lights","Photo Mode","Coastal Radio","Night Drive","Metro Map","Palm Shadows",
                "Traffic Tools","Clear Skies","Sunset Radio","Camera Tools","Harbour Lights","Ocean Drive"};
            var mods=examples.Select((name,i)=>new PortwatchMod("sample-"+i,name,"sample/Mod"+i,"github.com",
                i%2==0 ? "graphics" : "fun",[],i%2==0 ? "Custom lighting and shadows for the city." : "Extra controls for exploring the coast.",
                "v1."+i+".0",0,91+i*13,DateTimeOffset.UtcNow,[])).ToList();
            feed=new PortwatchCatalog(mods,true);
            var sample=Output("mod-fixture");
            Directory.CreateDirectory(Path.Combine(sample,"bin"));
            File.WriteAllText(Path.Combine(sample,"bin","larp.exe"),"");
            Directory.CreateDirectory(Path.Combine(sample,".alaska-mods"));
            Preferences.Write(Path.Combine(sample,".alaska-mods","registry.json"),mods.Take(6).Select((m,i)=>
                new Plugin(m.Repo,m.Version,i%2==0,new(){{"sample"+i+".asi","test"}},DateTime.UtcNow)).ToList());
        }
        Loaded += (_,_) => Dispatcher.InvokeAsync(async () =>
        {
            try
            {
                if (Environment.GetEnvironmentVariable("ALASKA_CHECK_GERO") == "1")
                {
                    if (!File.Exists(Path.Combine(AppContext.BaseDirectory,"portable.flag")))
                        throw new InvalidOperationException("GeroMod6 checks require an isolated portable build");
                    var vodka = ManagedRunners.Folder(Root,"Vodka");
                    if (Directory.Exists(vodka)) throw new InvalidOperationException("Expected a fresh Vodka fixture");
                    Directory.CreateDirectory(vodka);
                    File.WriteAllText(Path.Combine(vodka,"vodka.exe"),"");
                    File.WriteAllText(Path.Combine(vodka,".alaska-package.json"),"[]");
                    var gameFolder=Directory.CreateDirectory(Output("gero-game")).FullName;
                    var imageBytes=new byte[0x58+240];
                    "MZ"u8.CopyTo(imageBytes);
                    imageBytes[0x3c]=0x40;
                    "PE"u8.CopyTo(imageBytes.AsSpan(0x40));
                    BitConverter.GetBytes((ushort)0x8664).CopyTo(imageBytes,0x44);
                    imageBytes[0x54]=240;
                    BitConverter.GetBytes((ushort)0x20b).CopyTo(imageBytes,0x58);
                    File.WriteAllBytes(Path.Combine(gameFolder,GameFinder.ExeName),imageBytes);
                    File.WriteAllText(Path.Combine(gameFolder,"MicrosoftGame.Config"),"<Game><Identity Version='1.0.2.1'/></Game>");
                    foreach (var port in new[]{"LarpCity","Vodka"})
                    {
                        p.Game="";
                        selectedPort = port;
                        var store = ModsStoreFor(port);
                        var mods = Path.Combine(PortFolder(port),"mods");
                        Directory.CreateDirectory(mods);
                        void CheckCard(string route, string state)
                        {
                            Go(route);
                            UpdateLayout();
                            if (Descendants<TextBlock>(Body).Count(t=>t.Text=="GeroMod6")!=1)
                                throw new InvalidOperationException($"{port} {route} {state}");
                        }
                        CheckCard("Mods","available");
                        File.WriteAllText(Path.Combine(mods,"GeroMod6.asi"),"manual");
                        CheckCard("Mods","manual");
                        if (!Descendants<TextBlock>(Body).Any(t=>t.Text==T("Missing mod file")))
                            throw new InvalidOperationException("Incomplete installation not detected");
                        File.Delete(Path.Combine(mods,"GeroMod6.asi"));
                        p.Game=gameFolder;
                        var bundle=Trusted(port)!;
                        CheckCard("Mods","managed");
                        if (Descendants<Button>(Body).Any(b=>Equals(b.Content,T("Update"))))
                            throw new InvalidOperationException(port+" offered a redundant mod update");
                        if (!store.BundleComplete(store.List().Single()) ||
                            !Descendants<TextBlock>(Body).Any(t=>t.Text==T("Installed")+" · F12"))
                            throw new InvalidOperationException(port+" auto-install failed");
                        CheckCard("AddMods","managed");
                        if (!Descendants<Button>(Body).Any(b=>Equals(b.Content,T("Installed"))))
                            throw new InvalidOperationException(port+" installed action missing");
                        store.Toggle(store.List().Single(),bundle.Build);
                        CheckCard("Mods","disabled");
                    }
                    using var host = Process.GetCurrentProcess();
                    var end = new TaskCompletionSource();
                    var captionReady = new TaskCompletionSource();
                    var iconBytes = GameCaption.WindowIconBytes();
                    var frame = BitmapFrame.Create(new MemoryStream(iconBytes));
                    var rgba = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
                    var samplePixel = new byte[4];
                    foreach(var (x,y,alpha) in new[]{(0,0,0),(100,450,0),(500,500,0),(100,100,255),(200,450,255),(500,450,255)})
                    {
                        rgba.CopyPixels(new Int32Rect(x,y,1,1),samplePixel,4,0);
                        if(samplePixel[3]!=alpha)throw new InvalidOperationException("Game icon transparency");
                    }
                    var monitor = GameCaption.Watch(host,end.Task,captionReady);
                    var hidden = new Window { Title="Americas Launcher | 60 fps", ShowInTaskbar=false };
                    var hwnd = new System.Windows.Interop.WindowInteropHelper(hidden).EnsureHandle();
                    var result = new System.Text.StringBuilder(150);
                    for (int i=0; i<30; ++i)
                    {
                        await Task.Delay(10);
                        ReadCaption(hwnd,result,result.Capacity);
                        if (result.ToString()=="AlaskaLauncher | 60 fps") break;
                    }
                    if (result.ToString()!="AlaskaLauncher | 60 fps")
                        throw new InvalidOperationException("Hidden game title: "+result);
                    for(int i=0;i<100 && (ReadIcon(hwnd,127,0,0)==0 || ReadIcon(hwnd,127,1,0)==0);i++)
                        await Task.Delay(10);
                    if(ReadIcon(hwnd,127,0,0)==0 || ReadIcon(hwnd,127,1,0)==0)
                        throw new InvalidOperationException("Missing game window icon");
                    hidden.Close();
                    end.SetResult();
                    await monitor;
                    File.WriteAllText(Output("gero-ok.txt"),"LarpCity, Vodka, update buttons and pre-show title and icons passed");
                    Application.Current.Shutdown();
                    return;
                }
                // Verify a secondary game window without relying on MainWindowHandle.
                using (var fixture = Process.GetCurrentProcess())
                {
                    var game = new Window { Owner=this, Width=220, Height=80, ShowInTaskbar=false };
                    game.Show();
                    var stop = new TaskCompletionSource();
                    var ready = new TaskCompletionSource();
                    var watcher = GameCaption.Watch(fixture, stop.Task, ready);
                    await Task.Delay(60);
                    int fps = 60;
                    foreach (var legacy in new[]{"Americas","Americans","Americas Launcher"})
                    {
                        var suffix = $" | LarpCity {fps++} fps 16.7 ms/frame";
                        game.Title = legacy + suffix;
                        var title = new System.Text.StringBuilder(100);
                        var handle = new System.Windows.Interop.WindowInteropHelper(game).Handle;
                        for (int attempt = 0; attempt < 8; attempt++)
                        {
                            await Task.Delay(10);
                            ReadCaption(handle, title, title.Capacity);
                            if (title.ToString() == "AlaskaLauncher" + suffix) break;
                        }
                        if (title.ToString() != "AlaskaLauncher" + suffix)
                            throw new InvalidOperationException("Caption not updated: " + title);
                    }
                    stop.SetResult();
                    await watcher;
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
                    if (capture)
                    {
                        var confirmButtons = Row(Btn(T("No"), () => { }), Btn(T("Yes"), () => { }, true));
                        confirmButtons.HorizontalAlignment = HorizontalAlignment.Right;
                        confirmButtons.Margin = new(0, 10, 0, 0);
                        var confirm = DialogWindow(T("Administrator rights"),
                            T("The NVIDIA driver requires administrator rights. Retry the profile change as administrator?") + "\n\n" +
                            @"C:\Users\Player\AppData\Local\AlaskaLauncher\runners\LarpCity-NVIDIA\bin\larp.exe",
                            "comment-dots", confirmButtons);
                        confirm.Show();
                        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                        var confirmContent = (FrameworkElement)confirm.Content;
                        var confirmBitmap = new RenderTargetBitmap((int)Math.Ceiling(confirmContent.ActualWidth),
                            (int)Math.Ceiling(confirmContent.ActualHeight), 96, 96, PixelFormats.Pbgra32);
                        confirmBitmap.Render(confirmContent);
                        var confirmEncoder = new PngBitmapEncoder();
                        confirmEncoder.Frames.Add(BitmapFrame.Create(confirmBitmap));
                        using (var file = File.Create(Output($"Confirm-{language}.png"))) confirmEncoder.Save(file);
                        confirm.Close();
                    }
                    var prompt = InstallPrompt("v1.3.1", "NVIDIA",
                        new Asset("larp-v1.3.1-windows-FULL.zip", "", 133903155, null),
                        @"C:\Users\Player\AppData\Local\AlaskaLauncher\runners\LarpCity-NVIDIA", false);
                    prompt.Show();
                    await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                    var content = (FrameworkElement)prompt.Content;
                    var preview = new RenderTargetBitmap((int)Math.Ceiling(content.ActualWidth),
                        (int)Math.Ceiling(content.ActualHeight), 96, 96, PixelFormats.Pbgra32);
                    preview.Render(content);
                    var previewEncoder = new PngBitmapEncoder();
                    previewEncoder.Frames.Add(BitmapFrame.Create(preview));
                    using (var file = File.Create(Output($"Install-{language}.png"))) previewEncoder.Save(file);
                    prompt.Close();
                    var vodkaPrompt = InstallPrompt("v0.7.6", "Vodka",
                        new Asset("vodka-win64.zip", "", 20368307, null),
                        @"C:\Users\Player\AppData\Local\AlaskaLauncher\runners\Vodka", false);
                    vodkaPrompt.Show();
                    await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                    var vodkaContent = (FrameworkElement)vodkaPrompt.Content;
                    if (!Descendants<TextBlock>(vodkaContent).Any(t => t.Text.Contains("Direct3D 12", StringComparison.Ordinal)) ||
                        !Descendants<TextBlock>(vodkaContent).Any(t => t.Text == T("Vodka requirements").ToUpperInvariant()))
                        throw new InvalidOperationException("Vodka requirements dialog");
                    if (capture)
                    {
                        var vodkaPreview = new RenderTargetBitmap((int)Math.Ceiling(vodkaContent.ActualWidth),
                            (int)Math.Ceiling(vodkaContent.ActualHeight), 96, 96, PixelFormats.Pbgra32);
                        vodkaPreview.Render(vodkaContent);
                        var vodkaEncoder = new PngBitmapEncoder();
                        vodkaEncoder.Frames.Add(BitmapFrame.Create(vodkaPreview));
                        using var file = File.Create(Output($"Install-Vodka-{language}.png"));
                        vodkaEncoder.Save(file);
                    }
                    vodkaPrompt.Close();
                    Shell.Width = language == "de" ? 1100 : 1600; Shell.Height = language == "de" ? 700 : 900;
                    foreach (var route in capture ? new[]{"Home","Settings","Launch","Multiplayer"} : new[]{"Game","Keys","Downloads","Welcome","Mods","AddMods","Notes","Home","Support","Settings","Saves","Launch","Tools","Discord","Multiplayer","Compact"})
                    {
                        p.Compact = route == "Compact";
                        p.Folder = Output(route is "Home" or "Support" or "Launch" ? "empty-fixture" : "fixture");
                        if (route is "Mods" or "AddMods") p.Folder=Output("mod-fixture");
                        Go(route switch { "Compact" or "Support" => "Home", "Notes" => "Changelog", "Discord" => "Settings", _ => route });
                        if (Nav.Children.OfType<Button>().Count() != 9)
                            throw new InvalidOperationException("Unexpected navigation count");
                        if (Nav.Children.OfType<Button>().Any(b => System.Windows.Automation.AutomationProperties.GetName(b) == T("Controls")))
                            throw new InvalidOperationException("Controls must be inside Game settings");
                        if (route is "Game" or "Keys" &&
                            (!Descendants<Button>(Body).Any(b => Equals(b.Content, T("Settings"))) ||
                             !Descendants<Button>(Body).Any(b => Equals(b.Content, T("Controls")))))
                            throw new InvalidOperationException("Missing Game settings tabs");
                        if (p.Compact ? Nav.Children.OfType<Button>().Any(b => b.ToolTip == null)
                            : Nav.Children.OfType<Button>().Any(b => b.ToolTip != null))
                            throw new InvalidOperationException("Unexpected sidebar tooltip");
                        if (route is "Mods" or "AddMods")
                        {
                            int Buttons(string text)=>Descendants<Button>(Body).Count(b=>Equals(b.Content,T(text)));
                            if (route=="Mods")
                            {
                                foreach (var key in new[]{"Enabled","Disabled","All"})
                                {
                                    Descendants<Button>(Body).Single(b=>Equals(b.Content,T(key))).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                                    if (Buttons("Delete")!=(key=="All" ? 6 : 3)) throw new InvalidOperationException(key);
                                }
                                _ = Dispatcher.InvokeAsync(()=>{
                                    var dialog=OwnedWindows.OfType<Window>().Single(w=>w.Title==T("Delete mod?"));
                                    Descendants<Button>(dialog).Single(b=>b.IsCancel).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                                },DispatcherPriority.ApplicationIdle);
                                Descendants<Button>(Body).First(b=>Equals(b.Content,T("Delete"))).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                                if (ModsStoreFor(selectedPort).List().Count!=6) throw new InvalidOperationException("Cancel failed");
                            }
                            else if (Buttons("Install")!=7 || Buttons("Delete")!=0) throw new InvalidOperationException("Catalog actions");
                            var search=Descendants<TextBox>(Body).Single();
                            search.Text=route=="Mods" ? "Photo Mode" : "Clear Skies";
                            if (Buttons(route=="Mods" ? "Delete" : "Install")!=1) throw new InvalidOperationException("Mod search");
                            search.Clear();
                        }
                        if (route == "Saves" && Descendants<TextBlock>(Body).Count(t=>t.Text==T("Empty slot")) != 16)
                            throw new InvalidOperationException("Missing empty save slots");
                        if (route == "Notes")
                        {
                            var notes = Notes("## LarpCity v1.3.1\n\n> - **Windows** with `FULL.zip`\n> - *Linux*\n\n### Shader cache impact\n\n- **From 1.3.0** update [here](https://github.com/larpcity/larp).");
                            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                            var first=Descendants<Button>(Body).First(b=>Equals(b.Content,"v0.2.0"));
                            var old=Descendants<Button>(Body).Single(b=>Equals(b.Content,"v0.1.0"));
                            if (Descendants<Button>(Body).Count(b=>Equals(b.Content,"v0.2.0") || Equals(b.Content,"v0.1.0")) != 2)
                                throw new InvalidOperationException("Changelog versions");
                            old.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                            var last=Descendants<TextBlock>(Body).Single(t=>t.Text==T("First development build"));
                            if (last.TranslatePoint(new Point(),Body).Y>260)
                                throw new InvalidOperationException("Timeline failed");
                            first.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                            ((Button)notes.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        }
                        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                        Shell.UpdateLayout();
                        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                        if (page!="Home" && (PageHeader.ActualHeight<145 || PageHeader.Child is not Border {Child:TextBlock {Text.Length:>0}}))
                            throw new InvalidOperationException("Missing page header "+route);
                        if (route=="Support")
                        {
                            Viewport.ScrollToBottom();
                            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                        }
                        if (route=="Launch")
                        {
                            if (!Descendants<TextBlock>(Body).Any(t=>t.Text==T("Output console").ToUpperInvariant()))
                                throw new InvalidOperationException("Missing output console");
                            if (!Descendants<Button>(Body).Any(b=>Equals(b.Content,T("Copy"))))
                                throw new InvalidOperationException("Missing output console copy button");
                            var deck=Descendants<Viewbox>(Body).Single(v=>v.Child is Grid g && g.Width==880);
                            var center=deck.TranslatePoint(new Point(deck.ActualWidth/2,deck.ActualHeight/2),Viewport);
                            if (Math.Abs(center.Y-Viewport.ActualHeight/2)>2) throw new InvalidOperationException("Version cards not centered: "+center);
                            if (!Descendants<Button>(Body).Any(b=>System.Windows.Automation.AutomationProperties.GetName(b)==T("Install")+" · LarpCity"))
                                throw new InvalidOperationException("Missing LarpCity install action");
                            Viewport.ScrollToBottom();
                            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                            var consoleView = new RenderTargetBitmap((int)Shell.ActualWidth, (int)Shell.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                            consoleView.Render(Shell);
                            var consoleJpeg = new JpegBitmapEncoder { QualityLevel = 91 };
                            consoleJpeg.Frames.Add(BitmapFrame.Create(consoleView));
                            using (var file = File.Create(Output($"LaunchConsole-{language}.jpg"))) consoleJpeg.Save(file);
                            Viewport.ScrollToTop();
                            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                        }
                        if (route=="Home" && (!Descendants<Button>(Body).Any(b=>Equals(b.Content,"Vodka  ›")) ||
                            !Descendants<Button>(Body).Any(b=>Equals(b.Content,"VIctory Bogdy  ›"))))
                            throw new InvalidOperationException("Missing port link");
                        if (Shell.ActualWidth != Shell.Width || Shell.ActualHeight != Shell.Height ||
                            Nav.Children.Count == 0 || Body.Children.Count == 0 || Body.ActualHeight == 0)
                            throw new InvalidOperationException($"Unexpected layout {route} {language} {Shell.RenderSize}");
                        if (route == "Settings" &&
                            (!Descendants<TextBlock>(Body).Any(t => t.Text == "AlaskaLauncher · Samudinnye & Contributors") ||
                             SideMenu.Children.OfType<Button>().Any(b => Equals(b.Content, T("Changelog")))))
                            throw new InvalidOperationException("Settings footer or tabs");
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
                        if (route=="Launch")
                        {
                            if (selectedPort!="LarpCity") throw new InvalidOperationException("Default Launch port must be LarpCity");
                            Descendants<Button>(Body).Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)==PortTitle("Vodka"))
                                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                            if (selectedPort!="Vodka" || !Descendants<Button>(Body).Any(b=>System.Windows.Automation.AutomationProperties.GetName(b)==T("Install")+" · Vodka"))
                                throw new InvalidOperationException("Vodka carousel step failed");
                            if (Descendants<Button>(Body).Any(b=>System.Windows.Automation.AutomationProperties.GetName(b)==PortTitle("Victory")))
                                throw new InvalidOperationException("Carousel should not wrap past Vodka");
                            Descendants<Button>(Body).Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)==PortTitle("LarpCity"))
                                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                            Descendants<Button>(Body).Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)==PortTitle("Victory"))
                                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                            if (selectedPort!="Victory" || !Descendants<Button>(Body).Any(b=>System.Windows.Automation.AutomationProperties.GetName(b)==T("Install")+" · Victory"))
                                throw new InvalidOperationException("Victory carousel step failed");
                            if (Descendants<Button>(Body).Any(b=>System.Windows.Automation.AutomationProperties.GetName(b)==PortTitle("Vodka")))
                                throw new InvalidOperationException("Carousel should not wrap past Victory");
                            BrowseVersions("LarpCity");
                        }
                    }
                }
                Environment.Exit(0);
            }
            catch(Exception e) { TestFailure(e); }
        });
    }
}
