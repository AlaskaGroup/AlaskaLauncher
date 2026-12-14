using System.Windows.Media.Imaging;

namespace AlaskaLauncher;

public partial class MainWindow
{
    Button QuickAction()
    {
        var btn = Btn(playing ? T("RUNNING") : !Installed || !GameOk ? T("Start setup") : T("Play"),
            () => { if (!Installed || !GameOk) Go("Welcome"); else Play(); },true);
        btn.MinWidth=158; btn.Padding=new(17,5,17,5); btn.Height=45; btn.FontSize=15; btn.FontWeight=FontWeights.Bold; btn.Margin=new(0,0,0,5);
        btn.IsEnabled=!playing;
        return btn;
    }
    void QuickPlay()
    {
        var scene = new Grid();
        scene.RowDefinitions.Add(new RowDefinition());
        scene.RowDefinitions.Add(new RowDefinition { Height=GridLength.Auto });
        var primary = QuickAction();
        var gear = IconButton("gear",T("Game settings"),()=>Go("Game"));
        gear.Margin = new(12,0,0,5);
        gear.Background = ColorBrush("#63101422");
        var duration = TimeSpan.FromSeconds(Math.Max(0,p.Seconds));
        var platform = Installed ? LarpCityBuild.InstalledPlatform(Runner) : null;
        var info = Installed ? "LarpCity    ·    " + (platform == "Windows-Nvidia" ? "Windows-NVIDIA" : platform ?? "Windows x64")
            : T("Choose a runner and your game folder to start playing.");
        var title = TitleText("Grand Theft Auto VI",54);
        title.FontWeight = FontWeights.ExtraBold;
        var subtitle = Txt(info,16,"Ink",true);
        subtitle.Margin = new(2,7,0,22);
        homeUpdate = Row();
        RefreshUpdateControls();
        var hero = Stack(title,subtitle,Row(primary,gear),homeUpdate);
        hero.VerticalAlignment = VerticalAlignment.Center;
        hero.Margin = new(0,20,0,20);
        scene.Children.Add(hero);

        var cards = new System.Windows.Controls.Primitives.UniformGrid { Rows=1, Columns=3, Margin=new(-9,0,-9,0) };
        foreach (var (gpu,background) in new[]{("NVIDIA","sunset"),("AMD","marina"),("Intel Arc","wetlands")})
        {
            var key = gpu=="Intel Arc" ? "ARC" : gpu;
            bool active = Installed && p.Folder == "" && p.RunnerKey == key;
            bool installed = ManagedRunners.Installed(Root,key);
            var card = Btn("",()=>{platformFilter=key; Go("Launch");});
            card.Tag = "tile";
            card.Margin = new(9,0,9,0);
            card.Padding = new(0);
            card.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            card.Background = Artwork(background);
            card.BorderBrush = active ? B("Primary") : ColorBrush("#55FFFFFF");
            card.BorderThickness = new(active ? 2 : 1);
            var name = TitleText(gpu,27);
            var copy = Stack(Txt(active ? T("Active") : installed ? T("Installed") : "LarpCity    /    Windows",13,"Ink",true),name);
            copy.VerticalAlignment = VerticalAlignment.Bottom;
            var overlay = new Border { Background=Shade("#00090A18","#F8090A18"), CornerRadius=new(12),
                Padding=new(22,0,20,20), Child=copy };
            cards.SizeChanged += (_,_)=>overlay.Height=Math.Max(0,cards.ActualHeight-4);
            card.Content = overlay;
            System.Windows.Automation.AutomationProperties.SetName(card,gpu);
            var item = new Grid();
            item.Children.Add(card);
            var actions = VariantActions(key);
            actions.HorizontalAlignment = HorizontalAlignment.Right;
            actions.VerticalAlignment = VerticalAlignment.Top;
            actions.Margin = new(0,10,14,0);
            item.Children.Add(actions);
            cards.Children.Add(item);
        }
        var stats = Txt(T("Play time")+"    "+(long)duration.TotalHours+" h "+duration.Minutes.ToString("D2")+" min",13,"Soft");
        var header = Split(Heading(T("Available builds"),16),stats);
        header.Margin = new(0,0,0,10);
        var bottom = Stack(header,cards);
        bottom.Margin = new(0,0,0,44);
        Grid.SetRow(bottom,1);
        scene.Children.Add(bottom);
        void Resize()
        {
            scene.Height=Math.Max(530,Viewport.ViewportHeight);
            cards.Height=Math.Clamp(scene.Height*.29,155,255);
        }
        scene.Loaded += (_,_)=>Resize();
        Viewport.SizeChanged += ResizeHome;
        void ResizeHome(object sender, SizeChangedEventArgs args) => Resize();
        scene.Unloaded += (_,_)=>Viewport.SizeChanged -= ResizeHome;
        Add(scene);
    }

    WrapPanel VariantActions(string key)
    {
        var actions = Row();
        if (!ManagedRunners.Installed(Root,key))
            actions.Children.Add(Btn(T("Install"),()=>InstallVariant(key),true));
        else
        {
            if (p.Folder != "" || p.RunnerKey != key)
                actions.Children.Add(Btn(T("Use"),()=>{Edit(); Activate(key); Go(page);},true));
            actions.Children.Add(Btn(T("Delete"),()=>RemoveVariant(key)));
        }
        foreach (Button button in actions.Children)
        {
            button.IsEnabled = !playing && !busy;
            button.Padding = new(10,6,10,6);
            System.Windows.Automation.AutomationProperties.SetName(button,button.Content+" · "+key);
        }
        return actions;
    }

    string platformFilter = "NVIDIA";
    void LaunchPage()
    {
        var rows=Stack();
        var box=Card(rows); box.Background=ColorBrush("#191F28"); box.Padding=new(10); box.Margin=new(0);
        foreach (var (key,title,scene) in new[]{("NVIDIA","LarpCity",0),("AMD","LarpCity AMD",5),("ARC","LarpCity Intel Arc",7)})
        {
            var btn=Btn("",()=>{platformFilter=key;Go(page);}); btn.Padding=new(8); btn.Margin=new(0,2,0,2);
            btn.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            btn.Background=key==platformFilter ? ColorBrush("#303956") : Brushes.Transparent;
            btn.BorderBrush=key==platformFilter ? Accent : Brushes.Transparent;
            var info=new DockPanel();
            info.Children.Add(new Border { Width=44,Height=44,CornerRadius=new(10), Background=Scene(scene),Margin=new(0,0,10,0) });
            info.Children.Add(Stack(Heading(title,13),Txt("Windows-"+key,11,"Soft"))); btn.Content=info;
            rows.Children.Add(btn);
            rows.Children.Add(VariantActions(key));
        }
        bool current=Installed && p.Folder=="" && p.RunnerKey==platformFilter;
        var target = ManagedRunners.Folder(Root,platformFilter);
        var installed = ManagedRunners.Installed(Root,platformFilter);
        var status=Txt("●    "+(installed ? T(current ? "Active" : "Installed")+"   "+RunnerTag(target) : T("Not installed")),13,installed ? "Good" : "Soft",true);
        var file=Path.Combine(Data,"menu_style.ini");
        bool seriesS=Read(file).LastOrDefault(r=>r.Key=="console")?.Value=="series-s";
        Button ConsoleChoice(bool s)
        {
            var button=Pill(s ? "Series S" : "Series X",()=>{
                RequireRunner(); Snapshot(file); LarpCitySettings.SelectLaunchConsole(file,s); Go(page);
            },false);
            if(seriesS==s && current) { button.Background=ColorBrush("#1267BD"); button.Foreground=Brushes.White; }
            button.IsEnabled=current; return button;
        }
        void Fetch()=>TaskRun("GitHub",async token=>releases=await Library.Releases(token));
        var actions=Row();
        if (current) actions.Children.Add(QuickAction());
        if (installed) actions.Children.Add(Btn(T("Open folder"),()=>Open(target)));
        actions.Children.Add(ConsoleChoice(true)); actions.Children.Add(ConsoleChoice(false));
        var links=Row(Btn(T("Check releases"),Fetch));
        var details=Stack(status,Heading("LarpCity   ·   "+platformFilter,28),Txt(target,13,"Soft"),
            Txt(T("Select the Windows build that matches your graphics card."),13,"Soft"),actions,links,Row(ActionLink("GitHub  ↗",()=>Open("https://github.com/larpcity/larp/releases")),ActionLink(T("Locate"),Locate)));
        details.Margin=new(20,25,0,25); details.VerticalAlignment=VerticalAlignment.Center;
        var art=new Grid();
        var marina = new BitmapImage(new Uri("pack://application:,,,/Assets/marina.png"));
        art.Children.Add(new Border { CornerRadius=new(14), Background=new ImageBrush(marina) { Stretch=Stretch.UniformToFill } });
        art.Children.Add(new Border { CornerRadius=new(14), Background=new LinearGradientBrush(new GradientStopCollection{
            new(ColorBrush("#191F28").Color,0),new(ColorBrush("#191F28").Color,.36),new(Colors.Transparent,.72)},0) });
        var layer=Columns(details,new Border(),1.2,1,0); art.Children.Add(layer);
        art.MinHeight=392;
        var gear=IconButton("gear",T("Game settings"),()=>Go("Game"));
        gear.Margin=new(16); gear.HorizontalAlignment=HorizontalAlignment.Right;gear.VerticalAlignment=VerticalAlignment.Top;
        art.Children.Add(gear);
        var right=Stack(art);
        right.Children.Add(Card(Label(T("Game executable")),Txt(GameOk ? GameExe : GameFinder.ExeName),Row(Btn(T("Select game EXE"),()=>GamePath(Path.GetDirectoryName(Pick("Game|game_scarlett_master.exe")))))));
        right.Children.Add(Card(Txt(T("Run LarpCity once to generate settings.ini."),13),Txt(T("Applies on the next play")+"   ·   F10",13,"Soft"),
            Row(Btn(T("Game settings"),()=>Go("Game")),Btn(T("Keys & mouse"),()=>Go("Keys")))));
        right.Children.Add(Card(Heading(T("Downloads"),14),Txt(history.FirstOrDefault() ?? T("No tasks this session."),13,"Soft")));
        Add(Columns(box,right,-248,1,12));
        RunnerPackages();
    }
}
