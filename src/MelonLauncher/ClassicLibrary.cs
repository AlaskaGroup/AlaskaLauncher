using System.Windows.Media.Imaging;

namespace MelonLauncher;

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
        var settings = IconButton("gear",T("Settings"),()=>Go("Settings"));
        settings.HorizontalAlignment=HorizontalAlignment.Right; settings.VerticalAlignment=VerticalAlignment.Top;
        settings.Background=ColorBrush("#B015151B"); settings.Margin=new(20);
        var caption = Stack(TitleText(T("Quick Play"),48),
            Txt(Installed && GameOk ? "LarpCity    ·    " + T("Play") : T("Choose a runner and your game folder to start playing."),13),
            Txt(Installed ? T("Installed")+"    /    Windows x64" : T("You can change your installation in Settings."),12,"Soft"));
        foreach (TextBlock line in caption.Children) line.Margin=new(0,1,18,1);
        var strip = Split(caption,QuickAction()); strip.VerticalAlignment=VerticalAlignment.Bottom; strip.Margin=new(28,0,24,42);
        var artwork = new ImageBrush(new BitmapImage(new Uri("pack://application:,,,/Assets/skyline.jpg"))) { Stretch=Stretch.UniformToFill };
        var sides = new LinearGradientBrush(new GradientStopCollection {
            new(ColorBrush("#D0081329").Color,0), new(Colors.Transparent,.11),
            new(Colors.Transparent,.91), new(ColorBrush("#D0081329").Color,1)
        },0);
        var hero = new Grid();
        hero.Children.Add(new Border { Background=artwork,CornerRadius=new(15) });
        hero.Children.Add(new Border { Background=sides,CornerRadius=new(15) });
        hero.Children.Add(new Border { Background=Shade("#00081329","#FC081329"), CornerRadius=new(15), Margin=new(0,75,0,0) });
        hero.Children.Add(settings); hero.Children.Add(strip);
        hero.SizeChanged += (_,_) => hero.Height=Math.Clamp(hero.ActualWidth*.31,268,400);
        hero.Height=360; hero.Margin=new(0,0,0,27);
        Add(hero);
        var choices = Stack();
        foreach (var (gpu,color) in new[]{("NVIDIA","#84C000"),("AMD","#F02B34"),("Intel Arc","#24B9FB")})
        {
            var dot=Txt("●",11); dot.Foreground=ColorBrush(color);
            var manufacturer=Row(dot,Heading(gpu,13)); manufacturer.Width=96; manufacturer.VerticalAlignment=VerticalAlignment.Center;
            var platform = gpu == "Intel Arc" ? "ARC" : gpu;
            var button=Btn("LarpCity   ·   Windows-"+platform,()=>{platformFilter=platform;Go("Launch");});
            var row=new DockPanel(); row.Children.Add(manufacturer); row.Children.Add(Row(button));
            choices.Children.Add(Rule(row,6));
        }
        var time=TimeSpan.FromSeconds(p.Seconds);
        var duration=$"{(int)time.TotalHours} h {time.Minutes:D2} min";
        var last=p.Last?.ToLocalTime().ToString("d") ?? "—";
        var left=Stack(Heading(T("Available builds"),16),Card(choices),
            Split(Heading(T("Play time"),16),Txt(duration,13)),
            Card(Split(Heading("LarpCity",13),Txt(last,12,"Soft")), Row(Btn(T("Measure performance"),()=>Go("Tools")))));
        var shortcuts=Stack();
        foreach(var (glyph,title,desc,dest) in new[]{
            ("download",T("Launch"),T("Check releases to load available Windows packages."),"Launch"),
            ("gear",T("Game settings"),T("Graphics & display"),"Game"),
            ("keyboard",T("Controls"),T("Keys & mouse"),"Keys"),
            ("clock-rotate-left",T("Saves"),T("Backup history   /   10 slots"),"Saves"),
            ("puzzle-piece",T("Mods"),"Portwatch   /   GeroMod6","Mods")})
        {
            var content=new DockPanel(); content.Children.Add(Square(glyph));
            content.Children.Add(Stack(Heading(title,13),Txt(desc,12,"Soft")));
            var link=Btn("",()=>Go(dest)); link.Content=content; link.Background=Brushes.Transparent;
            link.HorizontalContentAlignment=HorizontalAlignment.Stretch; link.Padding=new(0,3,0,3); link.Margin=new(0);
            shortcuts.Children.Add(link);
        }
        var right=Stack(Heading(T("Quick access"),16),Card(shortcuts));
        Add(Columns(left,right));
    }

    string platformFilter = "NVIDIA";
    void LaunchPage()
    {
        var rows=Stack();
        var box=Card(rows); box.Background=ColorBrush("#0D1A2E"); box.Padding=new(10); box.Margin=new(0);
        foreach (var (key,title,scene) in new[]{("NVIDIA","LarpCity",0),("AMD","LarpCity AMD",5),("ARC","LarpCity Intel Arc",7)})
        {
            var btn=Btn("",()=>{platformFilter=key;Go(page);}); btn.Padding=new(8); btn.Margin=new(0,2,0,2);
            btn.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            btn.Background=key==platformFilter ? ColorBrush("#1A406B") : Brushes.Transparent;
            btn.BorderBrush=key==platformFilter ? Accent : Brushes.Transparent;
            var info=new DockPanel();
            info.Children.Add(new Border { Width=44,Height=44,CornerRadius=new(10), Background=Scene(scene),Margin=new(0,0,10,0) });
            info.Children.Add(Stack(Heading(title,13),Txt("Windows-"+key,11,"Soft"))); btn.Content=info;
            rows.Children.Add(btn);
        }
        bool current=Installed && (LarpCityBuild.InstalledPlatform(Runner)?.EndsWith(platformFilter,StringComparison.OrdinalIgnoreCase) ?? false);
        var status=Txt("●    "+(current ? T("Installed")+"   "+VersionTag : T("Not installed")),13,current ? "Good" : "Soft",true);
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
        var stable=releases.FirstOrDefault(r=>!r.prerelease && r.assets.Any(a=>a.Platform=="Windows-"+platformFilter));
        var asset=stable?.assets.First(a=>a.Platform=="Windows-"+platformFilter);
        var actions=Row();
        if (current) actions.Children.Add(QuickAction());
        else if (asset != null && p.Folder=="") actions.Children.Add(Btn(T("Install"),()=>Install(stable!,asset,false),true));
        actions.Children.Add(ConsoleChoice(true)); actions.Children.Add(ConsoleChoice(false));
        var links=Row(Btn(T("Check releases"),Fetch,!current && asset==null));
        var details=Stack(status,Heading("LarpCity   ·   "+platformFilter,28),Txt(current ? Runner : T("Choose a Windows build to get started."),13,"Soft"),
            Txt(T("Select the Windows build that matches your graphics card."),13,"Soft"),actions,links,Row(ActionLink("GitHub  ↗",()=>Open("https://github.com/larpcity/larp/releases")),ActionLink(T("Locate"),Locate)));
        details.Margin=new(20,25,0,25); details.VerticalAlignment=VerticalAlignment.Center;
        var art=new Grid();
        var picture = new Grid { Margin = new(0,8,7,8) };
        picture.RowDefinitions.Add(new RowDefinition());
        picture.RowDefinitions.Add(new RowDefinition());
        foreach (int i in new[]{0,1,2}) picture.ColumnDefinitions.Add(new ColumnDefinition { Width=new(i==0 ? 1.4 : 1,GridUnitType.Star) });
        int coverScene = platformFilter switch { "AMD"=>5, "ARC"=>7, _=>0 };
        foreach (var (index,col,row,span) in new[]{(2,0,0,2),(coverScene,1,0,1),(4,1,1,1),(10,2,0,1),(11,2,1,1)})
        {
            var tile = new Border { Background=Scene(index), Margin=new(3), CornerRadius=new(6) };
            Grid.SetColumn(tile,col);Grid.SetRow(tile,row);Grid.SetRowSpan(tile,span);
            picture.Children.Add(tile);
        }
        art.Background=B("Ground");
        art.Children.Add(Columns(new Border(),picture,.58,1,0));
        art.Children.Add(new Border { CornerRadius=new(14), Background=new LinearGradientBrush(new GradientStopCollection{
            new(ColorBrush("#102039").Color,0),new(ColorBrush("#102039").Color,.36),new(Colors.Transparent,.72)},0) });
        var layer=Columns(details,new Border(),1.2,1,0); art.Children.Add(layer);
        art.MinHeight=392;
        var gear=IconButton("gear",T("Game settings"),()=>Go("Game"));
        gear.Margin=new(16); gear.HorizontalAlignment=HorizontalAlignment.Right;gear.VerticalAlignment=VerticalAlignment.Top;
        art.Children.Add(gear);
        var right=Stack(art);
        right.Children.Add(Card(Txt(T("Run LarpCity once to generate settings.ini."),13),Txt(T("Applies on the next play")+"   ·   F10",13,"Soft"),
            Row(Btn(T("Game settings"),()=>Go("Game")),Btn(T("Keys & mouse"),()=>Go("Keys")))));
        right.Children.Add(Card(Heading(T("Downloads"),14),Txt(history.FirstOrDefault() ?? T("No tasks this session."),13,"Soft")));
        Add(Columns(box,right,-248,1,12));
        RunnerPackages();
    }
}
