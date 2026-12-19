using System.Windows.Input;
using System.Windows.Media.Animation;

namespace AlaskaLauncher;

public partial class MainWindow
{
    bool showPackages;
    void LaunchPage()
    {
        var port=PortKeys.Contains(selectedPort) ? selectedPort : "LarpCity";
        int index=Array.IndexOf(PortKeys,port);
        bool larp=port=="LarpCity";
        bool vodka=port=="Vodka";
        bool victory=port=="Victory";
        var key=larp ? platformFilter : port;
        var target=ManagedRunners.Folder(Root,key);
        var installed=ManagedRunners.Installed(Root,key);
        bool current=installed && ActivePort==port && (!larp || (p.Folder=="" && p.RunnerKey==key));
        var deck=new Grid { Width=880,Height=364, ClipToBounds=true };
        void Move(int delta)
        {
            int next=index+delta;
            if (next<0 || next>=PortKeys.Length) return;
            BrowseVersions(PortKeys[next],null,delta);
        }
        foreach (int dir in new[]{-1,1})
        {
            int neighborIndex=index+dir;
            if (neighborIndex<0 || neighborIndex>=PortKeys.Length) continue;
            string neighbor=PortKeys[neighborIndex];
            var side=VersionCover(neighbor,false);
            side.OpacityMask=dir<0 ? Shade("#00FFFFFF","#CDFFFFFF",0) : Shade("#CDFFFFFF","#00FFFFFF",0);
            side.Width=168; side.Height=302;
            side.HorizontalAlignment=dir<0 ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            side.Margin=new(80,0,80,0);
            InteractiveCard(side,()=>Move(dir),1.03,B("Edge"));
            deck.Children.Add(side);
            var arrow=Btn(dir<0 ? "‹" : "›",()=>Move(dir));
            arrow.Width=52; arrow.Height=66; arrow.FontSize=42;
            arrow.Padding=new(0,0,0,7); arrow.Margin=new(8);
            arrow.Background=Brushes.Transparent;
            arrow.HorizontalAlignment=side.HorizontalAlignment;
            System.Windows.Automation.AutomationProperties.SetName(arrow,PortTitle(neighbor));
            deck.Children.Add(arrow);
        }
        var centerCard=VersionCover(port,true);
        if (carouselSlideDir!=0)
        {
            var ease=new CubicEase { EasingMode=EasingMode.EaseOut };
            var group=new TransformGroup();
            var slide=new TranslateTransform(carouselSlideDir*48,0);
            var scale=new ScaleTransform(0.94,0.94);
            group.Children.Add(scale);
            group.Children.Add(slide);
            centerCard.RenderTransformOrigin=new(0.5,0.5);
            centerCard.RenderTransform=group;
            slide.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation(carouselSlideDir*48,0,TimeSpan.FromMilliseconds(220)) { EasingFunction=ease });
            scale.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(0.94,1,TimeSpan.FromMilliseconds(220)) { EasingFunction=ease });
            scale.BeginAnimation(ScaleTransform.ScaleYProperty,new DoubleAnimation(0.94,1,TimeSpan.FromMilliseconds(220)) { EasingFunction=ease });
#if !VISUAL_CHECK
            centerCard.BeginAnimation(OpacityProperty,new DoubleAnimation(0.35,1,TimeSpan.FromMilliseconds(200)) { EasingFunction=ease });
#endif
            carouselSlideDir=0;
        }
        deck.Children.Add(centerCard);
        var view=new Viewbox { Child=deck,Stretch=Stretch.Uniform,Margin=new(12,0,12,0) };

        void Use()
        {
            Edit();
            if (vodka || victory) { p.Port=port; p.UseVodka=vodka; Save(); }
            else Activate(key);
        }
        var play=Btn(playing ? T("RUNNING") : T(installed ? "Play" : "Install"),()=>{
            if (!installed) { if (vodka) InstallVodka(); else if (victory) InstallVictory(); else InstallVariant(key); return; }
            Use();
            if (GameOk) Play(); else Go("Welcome");
        },true);
        play.Width=197; play.Height=44; play.FontSize=16;
        play.IsEnabled=!playing && !busy;
        System.Windows.Automation.AutomationProperties.SetName(play,play.Content+" · "+port);
        var commands=new List<(string,Action)>();
        commands.Add((T("Check for updates"),()=>CheckPort(port)));
        if (larp) commands.Add(($"NVIDIA Shader Heap Fix ({NvidiaProfile.RecommendedHeapMiB(GraphicsMemory.NvidiaMiB())} MiB)",()=>FixShaderHeap(key)));
        if (installed)
        {
            if (!current) commands.Add((T("Use"),()=>{Use();Go(page);}));
            commands.Add((T("Open folder"),()=>Open(target)));
            if (vodka && File.Exists(Path.Combine(target,"vodka-launcher.exe")))
                commands.Add(("Vodka · "+T("Settings"),()=>Open(Path.Combine(target,"vodka-launcher.exe"))));
            commands.Add((T("Delete"),()=>RemoveVariant(key)));
        }
        if (larp)
        {
            commands.Add((T("Install from ZIP"),()=>InstallVariant(key,local:true)));
            commands.Add((T("Locate"),Locate));
        }
        else if (vodka) commands.Add(("GitHub ↗",()=>Open("https://github.com/skuza-oss/vodka/releases")));
        else commands.Add(("GitHub ↗",()=>Open("https://github.com/ByBogdy/victory-bogdy/releases")));
        var more=ChoiceButton("",commands.Select((c,i)=>(i.ToString(),c.Item1)),i=>commands[int.Parse(i)].Item2(),larp ? 288 : 214);
        more.Width=44;more.Height=44;more.Padding=new(0);more.Margin=new(0,3,0,3);
        more.HorizontalContentAlignment=HorizontalAlignment.Center; more.Content="⋮"; more.FontSize=24;
        more.ToolTip=T("More"); more.IsEnabled=!playing && !busy;
        System.Windows.Automation.AutomationProperties.SetName(more,T("More"));
        var actions=Row(play,more); actions.HorizontalAlignment=HorizontalAlignment.Center;
        actions.Margin=new(0,12,0,8);
        var controls=Stack(actions);
        if (larp)
        {
            var gpuRow=Row(); gpuRow.HorizontalAlignment=HorizontalAlignment.Center;
            foreach (var gpuKey in ManagedRunners.Keys)
                gpuRow.Children.Add(Pill(Gpu(gpuKey),()=>BrowseVersions("LarpCity",gpuKey),platformFilter==gpuKey));
            if (current)
            {
                var file=Path.Combine(Data,"menu_style.ini");
                bool seriesS=LarpCitySettings.LaunchConsole(Read(file).LastOrDefault(r=>r.Key=="console")?.Value, GraphicsMemory.DedicatedMiB())=="series-s";
                Button ConsoleChoice(bool s)=>Pill(s ? "Series S" : "Series X",()=>{
                    Edit(); RequireRunner(); Snapshot(file); LarpCitySettings.SelectLaunchConsole(file,s); Go(page);
                },seriesS==s);
                gpuRow.Children.Add(ConsoleChoice(true));
                gpuRow.Children.Add(ConsoleChoice(false));
                gpuRow.Children.Add(IconButton("gear",T("Game settings"),()=>Go("Game")));
            }
            controls.Children.Add(gpuRow);
        }
        var stage=new Grid { Focusable=true };
        stage.KeyDown+=(_,e)=>{
            if (e.Key==Key.Left) { Move(-1); e.Handled=true; }
            else if (e.Key==Key.Right) { Move(1); e.Handled=true; }
        };
        stage.Children.Add(view);
        stage.Children.Add(controls);
        view.VerticalAlignment=VerticalAlignment.Center;
        controls.VerticalAlignment=VerticalAlignment.Top;
        void Fit()
        {
            double reserve=larp ? 118 : 82;
            stage.Height=Math.Max(272+2*reserve,Viewport.ActualHeight);
            view.Height=Math.Min(448,Math.Min(stage.Height-2*reserve,Math.Max(272,(Viewport.ActualWidth-24)*364/880)));
            controls.Margin=new(0,(stage.Height+view.Height)/2,0,0);
        }
        stage.Loaded+=(_,_)=>Fit();
        void Resize(object sender,SizeChangedEventArgs args)=>Fit();
        Viewport.SizeChanged+=Resize;
        stage.Unloaded+=(_,_)=>Viewport.SizeChanged-=Resize;
        Add(stage);
        if (vodka && showPackages && vodkaLatest!=null)
        {
            var update=installed && Newer(target,vodkaLatest);
            var info=Card(Label("Vodka   ·   "+vodkaLatest.tag_name),
                update ? Btn(T("Update"),()=>InstallVodka(),true) : Txt(T(installed ? "Up to date" : "Not installed")));
            info.Margin=new(32,12,32,28);Add(info);
        }
        else if (victory && showPackages && victoryLatest!=null)
        {
            var update=installed && Newer(target,victoryLatest);
            var info=Card(Label("VIctory Bogdy   ·   "+victoryLatest.tag_name),
                update ? Btn(T("Update"),()=>InstallVictory(),true) : Txt(T(installed ? "Up to date" : "Not installed")));
            info.Margin=new(32,12,32,28);Add(info);
        }
        else if (larp) RunnerPackages();
        ConsoleSection();
        if (showPackages) Dispatcher.InvokeAsync(()=>{if (page=="Launch") Viewport.ScrollToVerticalOffset(actions.TranslatePoint(new Point(),Body).Y);},
            System.Windows.Threading.DispatcherPriority.Loaded);
    }

    Border VersionCover(string port,bool center)
    {
        bool larp=port=="LarpCity";
        var key=larp ? platformFilter : port;
        bool installed=ManagedRunners.Installed(Root,key);
        var title=PortTitle(port);
        var art=new Grid();
        var caption=Stack();
        var name=TitleText(title,center ? 26 : 18);
        name.HorizontalAlignment=HorizontalAlignment.Center;
        caption.Children.Add(name);
        if (center)
        {
            var state=Txt(installed ? T("Installed")+"   ·   "+RunnerTag(ManagedRunners.Folder(Root,key)) : T("Not installed"),14,"Soft");
            state.HorizontalAlignment=HorizontalAlignment.Center;
            caption.Children.Add(state);
            var icon=PortIcon(port,52);
            icon.Margin=new(18);icon.VerticalAlignment=VerticalAlignment.Top;icon.HorizontalAlignment=HorizontalAlignment.Left;
            art.Children.Add(icon);
            var platform=Txt(larp ? Gpu(key) : "Windows x64",15,"Ink",true);
            art.Children.Add(new Border { Background=ColorBrush("#BE10141B"), CornerRadius=new(8),Padding=new(12,3,6,3),
                HorizontalAlignment=HorizontalAlignment.Right, VerticalAlignment=VerticalAlignment.Top, Margin=new(18),Child=platform });
        }
        art.Children.Add(new Border { Background=B("Panel"),CornerRadius=new(0,0,18,18),Padding=new(8,14,8,12),
            VerticalAlignment=VerticalAlignment.Bottom, Child=caption });
        return new Border { Width=328,Height=360,CornerRadius=new(20),Background=Artwork(PortArtwork(port,platformFilter)),
            BorderBrush=center ? Accent : B("Edge"),BorderThickness=new(2),Child=art };
    }

    static bool Newer(string folder,Release release)=>
        Version.TryParse(RunnerTag(folder).TrimStart('v'),out var old) &&
        Version.TryParse(release.tag_name.TrimStart('v'),out var next) && next>old;

    void CheckPort(string port)
    {
        TaskRun(PortTitle(port),async token=>{
            var query=LoadPort(port,token);
            portQueries[port]=query;
            portChecked[port]=DateTime.UtcNow;
            await query;
            showPackages=page=="Launch" && selectedPort==port;
        });
    }

    void InstallVodka()
    {
        TaskRun("Vodka",async token=>{
            var release=await Library.VodkaRelease(token);
            var package=release.assets.Single(a=>a.name=="vodka-win64.zip");
            var folder=ManagedRunners.Folder(Root,"Vodka");
            RunnerPackage.RequireRealFolder(folder);
            bool installed=ManagedRunners.Installed(Root,"Vodka");
            if (installed && !Newer(folder,release)) throw new IOException(T("Up to date"));
            if (InstallPrompt(release.tag_name,"Vodka",package,folder,installed).ShowDialog()!=true)
                throw new OperationCanceledException();
            var report=new Progress<long>(n=>{if (busy) Activity.Text=progress=$"Vodka   {n*100/package.size}%";});
            Log("Starting Vodka runtimes", ConsoleLevel.Start);
            await VodkaRuntimes.InstallAsync(folder, status => {
                if (!busy) return;
                progress = "Vodka runtimes   " + status;
                Activity.Text = "Vodka runtimes";
                Notice(progress);
                Log("Installing Vodka runtime   " + status, ConsoleLevel.Info);
            }, token);
            Log("Vodka runtimes ready", ConsoleLevel.Info);
            await Library.Install(package,release.tag_name,folder,Path.Combine(Root,"downloads"),Idle,report,token,"Vodka",p.Game);
            vodkaLatest=release;
            p.Port="Vodka";
            p.UseVodka=true;
            p.SelectedPort=selectedPort="Vodka";
            Save();
            EnsureOfficialBundle("Vodka");
        });
    }

    void InstallVictory()
    {
        TaskRun("VIctory Bogdy",async token=>{
            var release=await Library.VictoryRelease(token);
            var package=release.assets.First(Library.IsVictoryZip);
            var folder=ManagedRunners.Folder(Root,"Victory");
            RunnerPackage.RequireRealFolder(folder);
            bool installed=ManagedRunners.Installed(Root,"Victory");
            if (installed && !Newer(folder,release)) throw new IOException(T("Up to date"));
            if (InstallPrompt(release.tag_name,"Victory",package,folder,installed).ShowDialog()!=true)
                throw new OperationCanceledException();
            var report=new Progress<long>(n=>{if (busy) Activity.Text=progress=$"VIctory Bogdy   {n*100/package.size}%";});
            await Library.Install(package,release.tag_name,folder,Path.Combine(Root,"downloads"),Idle,report,token,"Victory",p.Game);
            victoryLatest=release;
            p.Port="Victory";
            p.UseVodka=false;
            p.SelectedPort=selectedPort="Victory";
            Save();
        });
    }
}
