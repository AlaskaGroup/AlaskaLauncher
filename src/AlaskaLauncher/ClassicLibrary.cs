namespace AlaskaLauncher;

public partial class MainWindow
{
    static readonly string[] PortKeys = ["Vodka", "LarpCity", "Victory"];
    string platformFilter = "NVIDIA";
    string selectedPort = "LarpCity";
    int carouselSlideDir;
    Release? vodkaLatest;
    Release? victoryLatest;
    readonly Dictionary<string,Task<Release?>> portQueries = new();
    readonly Dictionary<string,DateTime> portChecked = new();

    static string Gpu(string key) => key=="ARC" ? "Intel Arc" : key;
    static string Picture(string key) => key switch { "AMD"=>"marina", "ARC"=>"wetlands", _=>"sunset" };
    static string PortTitle(string port) => port switch { "Vodka"=>"Vodka", "Victory"=>"VIctory Bogdy", _=>"LarpCity" };
    static string PortArtwork(string port, string gpu) => port switch { "Vodka"=>"marina", "Victory"=>"skyline.jpg", _=>Picture(gpu) };
    static Border PortIcon(string port,int size) => new() { Width=size,Height=size,CornerRadius=new(size*.22),
        Background=Artwork(port switch { "Vodka"=>"vodka", "Victory"=>"victory", _=>"larpcity" }), VerticalAlignment=VerticalAlignment.Center };

    void BrowseVersions(string port, string? key=null, int slideDir=0)
    {
        showPackages=false;
        selectedPort=PortKeys.Contains(port) ? port : "LarpCity";
        if (p.SelectedPort != selectedPort) { p.SelectedPort = selectedPort; Save(); }
        if (key!=null) platformFilter=key;
        carouselSlideDir=slideDir;
        Go("Launch");
    }

    void BrowseVersions(bool vodka, string key="NVIDIA") =>
        BrowseVersions(vodka ? "Vodka" : "LarpCity", key);

    async Task<Release?> LoadPort(string port,CancellationToken token=default)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
        limit.CancelAfter(TimeSpan.FromSeconds(12));
        if (port=="Vodka") return vodkaLatest=await Library.VodkaRelease(limit.Token);
        if (port=="Victory") return victoryLatest=await Library.VictoryRelease(limit.Token);
        var all=await Library.Releases(limit.Token);
        releases=all;
        return all.Where(r=>!r.prerelease && r.assets.Any(a=>a.Platform!=null))
            .OrderByDescending(r=>r.published_at).FirstOrDefault();
    }

    async void FillVersion(TextBlock label,string port,bool manual=false)
    {
        try
        {
            if (!portQueries.TryGetValue(port,out var query) ||
                query.IsCompleted && (manual || DateTime.UtcNow-portChecked[port]>TimeSpan.FromMinutes(10)))
            {
                if (!manual && !p.CheckLauncherUpdates) { label.Text=T("Check for updates"); return; }
                portChecked[port]=DateTime.UtcNow;
                portQueries[port]=query=LoadPort(port);
            }
            label.Text=T("Loading…");
            var result=await query;
            label.Text=result==null ? T("Install from ZIP") : T("Latest")+"   "+result.tag_name;
        }
        catch (Exception ex) { label.Text=T("Check for updates"); label.ToolTip=ex.Message; }
    }

    void QuickPlay()
    {
        var activePort=ActivePort;
        bool ready=activePort is "Vodka" or "Victory" ? ManagedRunners.Installed(Root,activePort) : Installed;
        var primary=Btn(playing ? T("RUNNING") : ready && GameOk ? T("Play") : T("Start setup"),()=>{
            if (!ready) BrowseVersions(activePort);
            else if (!GameOk) Go("Welcome");
            else Play();
        },true);
        primary.Width=164; primary.Height=46; primary.FontSize=16;
        primary.IsEnabled=!playing && !busy;
        var gear=IconButton("gear",T("Game settings"),()=>Go("Game"));
        gear.Width=gear.Height=46; gear.Margin=new(4,3,0,3);
        var title=TitleText("Grand Theft Auto VI",52);
        title.FontWeight=FontWeights.ExtraBold;
        homeUpdate=Row();
        RefreshUpdateControls();
        var caption=Txt(ready ? PortTitle(activePort)+"   ·   "+(activePort!="LarpCity" || p.RunnerKey=="" ? "Windows x64" : Gpu(p.RunnerKey))
            : T("Choose a runner and your game folder to start playing."),15,"Ink",true);
        caption.Margin=new(2,7,0,18);
        var copy=Stack(title,caption,Row(primary,gear),homeUpdate);
        copy.VerticalAlignment=VerticalAlignment.Center;
        copy.Margin=new(42,46,24,26);
        entranceTarget=copy;
        var ground=((SolidColorBrush)B("Ground")).Color;
        var hero=new Border { Background=Artwork("sunset"), Child=new Border {
            Background=Shade("#DE090D1D","#06090D1D",0),Child=new Border {
                Background=new LinearGradientBrush(new GradientStopCollection {
                    new(Color.FromArgb(0x00,ground.R,ground.G,ground.B),0.00),
                    new(Color.FromArgb(0x16,ground.R,ground.G,ground.B),0.34),
                    new(Color.FromArgb(0x52,ground.R,ground.G,ground.B),0.60),
                    new(Color.FromArgb(0xA6,ground.R,ground.G,ground.B),0.79),
                    new(Color.FromArgb(0xE2,ground.R,ground.G,ground.B),0.91),
                    new(ground,1.00)
                },90),
                Child=copy } } };
        void Resize(object? sender,SizeChangedEventArgs? args)=>hero.Height=Math.Clamp(Viewport.ActualHeight*.61,320,590);
        Resize(null,null);
        Viewport.SizeChanged+=Resize;
        hero.Unloaded+=(_,_)=>Viewport.SizeChanged-=Resize;
        var duration=TimeSpan.FromSeconds(Math.Max(0,p.Seconds));
        var stats=Txt(T("Play time")+"   "+(long)duration.TotalHours+" h "+duration.Minutes.ToString("D2")+" min",13,"Soft");
        var support=Stack(Split(TitleText(T("Supported systems"),25),stats));
        support.Margin=new(36,30,36,36);
        var tiles=new System.Windows.Controls.Primitives.UniformGrid { Rows=1, Margin=new(-6,16,-6,32) };
        foreach (var key in new[]{"Windows 11","NVIDIA","AMD","ARC"})
        {
            bool os=key=="Windows 11";
            var tile=Btn("",()=>BrowseVersions("LarpCity",os ? "NVIDIA" : key));
            tile.Background=Shade("#202938","#161C26"); tile.BorderBrush=B("Edge"); tile.Margin=new(6,0,6,0);
            tile.Padding=new(15,18,12,18); tile.Tag="tile";
            tile.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            var icon=Glyph(os ? "window-maximize" : "gamepad",20);
            var tone=ColorBrush(key switch { "NVIDIA"=>"#A3DB66","AMD"=>"#FF8980","ARC"=>"#69C5FF",_=>"#99ADFF" });
            ((System.Windows.Shapes.Path)icon.Child).Fill=tone;
            var category=Txt(T(os ? "System" : "Graphics").ToUpperInvariant(),11,"Mint",true);
            category.Foreground=tone;
            var gpu=Txt(Gpu(key),18,"Ink",true);
            string status;
            if (os) status="x64   ·   Direct3D 12";
            else if (ManagedRunners.Installed(Root,key))
                status=T(activePort=="LarpCity" && p.Folder=="" && p.RunnerKey==key ? "Active" : "Installed")+"   "+RunnerTag(ManagedRunners.Folder(Root,key));
            else status=T("Not installed");
            var info=Txt(status,13,"Soft");
            tile.Content=Stack(Split(category,icon),gpu,info);
            System.Windows.Automation.AutomationProperties.SetName(tile,Gpu(key));
            tiles.Children.Add(tile);
        }
        support.Children.Add(tiles);
        support.Children.Add(TitleText(T("Supported ports"),25));
        Border Port(string port,string art,string summary)
        {
            var latest=Txt("",13,"Mint",true);
            FillVersion(latest,port);
            var check=IconButton("rotate",T("Check for updates"),()=>FillVersion(latest,port,true));
            var name=ActionLink(PortTitle(port)+"  ›",()=>BrowseVersions(port));
            name.HorizontalAlignment=HorizontalAlignment.Left;
            name.Foreground=B("Ink"); name.FontSize=18; name.Padding=new(0);name.Margin=new(0);
            var header=Columns(PortIcon(port,46),Split(Stack(name,latest),check),-46,1,14);
            var description=Txt(T(summary),14,"Soft");
            description.Margin=new(0,14,0,0);
            var card=Card();
            card.Padding=new(0);card.CornerRadius=new(15);card.Margin=new(6,16,6,0);
            card.Background=Artwork(art);
            var text=Stack(header,description); text.VerticalAlignment=VerticalAlignment.Bottom;
            text.Effect=new System.Windows.Media.Effects.DropShadowEffect { BlurRadius=6,ShadowDepth=1,Opacity=.9 };
            card.Child=new Border { CornerRadius=new(14),Padding=new(20),MinHeight=218,
                Background=Shade("#090B1020","#FA0B101D"),Child=text };
            InteractiveCard(card,()=>BrowseVersions(port),1.015,B("Edge"));
            return card;
        }
        var ports=new System.Windows.Controls.Primitives.UniformGrid { Rows=1, Margin=new(-6,0,-6,0) };
        ports.Children.Add(Port("Vodka","Leonida_Keys_01.jpg","One Windows x64 build using Direct3D 12."));
        ports.Children.Add(Port("LarpCity","Vice_City_01.jpg","Windows builds for NVIDIA, AMD and Intel Arc."));
        ports.Children.Add(Port("Victory","coast.jpg","AMD Radeon and experimental NVIDIA Windows x64 build."));
        support.Children.Add(ports);
        Add(hero,support);
    }
}
