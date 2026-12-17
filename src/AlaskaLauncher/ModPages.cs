namespace AlaskaLauncher;

public partial class MainWindow
{
    Action? modRefresh;

    Window DeleteModPrompt(Plugin mod,string name)
    {
        var dialog=new Window {
            Owner=this, Title=T("Delete mod?"), WindowStartupLocation=WindowStartupLocation.CenterOwner,
            Width=Math.Min(470,SystemParameters.WorkArea.Width), SizeToContent=SizeToContent.Height,
            WindowStyle=WindowStyle.None, ShowInTaskbar=false, ResizeMode=ResizeMode.NoResize,
            Background=B("Ground"),Foreground=B("Ink")
        };
        var cancel=Btn(T("Cancel"),()=>dialog.DialogResult=false);
        cancel.IsCancel=true;
        dialog.Loaded+=(_,_)=>cancel.Focus();
        var remove=Btn(T("Delete"),()=>dialog.DialogResult=true);
        remove.Background=ColorBrush("#B72B44");remove.Foreground=Brushes.White;
        var actions=Row(cancel,remove);
        actions.HorizontalAlignment=HorizontalAlignment.Right;
        var files=new ScrollViewer { MaxHeight=160,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
            Content=Txt(string.Join(Environment.NewLine,mod.Files.Keys),13,"Soft") };
        dialog.Content=new Border { Background=B("Ground"),BorderBrush=B("Edge"),BorderThickness=new(1),
            Padding=new(22),Child=Stack(TitleText(T("Delete mod?"),25),Card(Txt(name,17,"Ink",true),files),actions) };
        return dialog;
    }

    void Mods(bool browse)
    {
        var port=selectedPort;
        EnsureOfficialBundle(port);
        var store=ModsStoreFor(port);
        var portReady=PortInstalled(port);
        var installed=portReady ? store.List() : [];
        var bundle=Trusted();
        bool available=GeroCompatible(port,bundle);
        var search=SearchBox(double.NaN);
        search.Text=browse ? catalogQuery : modQuery;
        search.Padding=new(12,9,38,9);
        var field=new Grid { Margin=new(0,0,14,0) };
        field.Children.Add(WithHint(search));
        var glass=Glyph("magnifying-glass");
        glass.HorizontalAlignment=HorizontalAlignment.Right;
        glass.Margin=new(0,0,14,8); glass.IsHitTestVisible=false;
        field.Children.Add(glass);
        var controls=Row();
        var filters=browse ? new[]{("", "All"),("fun","Just for fun"),("graphics","Graphics")} :
            new[]{("", "All"),("on","Enabled"),("off","Disabled")};
        foreach (var (key,label) in filters)
        {
            var filter=Btn(T(label),()=>{
                if (browse) catalogFilter=key; else modFilter=key;
                Go(page);
            });
            filter.Background=(browse ? catalogFilter : modFilter)==key ? B("Primary") : B("Lift");
            filter.Height=38; filter.Padding=new(12,0,12,0); filter.Margin=new(0,0,6,8);
            controls.Children.Add(filter);
        }
        var import=Btn(T("Import mod"),()=>{ if (portReady) Import(); else BrowseVersions(port); });
        import.Height=38; import.Padding=new(12,0,12,0); import.Margin=new(0,0,6,8);
        controls.Children.Add(import);
        var navigate=Btn(browse ? "‹   "+T("Mods") : T("Add mods"),()=>Go(browse ? "Mods" : "AddMods"),true);
        navigate.Height=38;navigate.Margin=new(8,0,0,8);
        controls.Children.Add(navigate);
        var toolbar=Split(field,controls);
        toolbar.Margin=new(26,20,26,4);
        Add(toolbar);
        var grid=new System.Windows.Controls.Primitives.UniformGrid { Columns=3, Margin=new(19,0,19,0) };
        grid.SizeChanged+=(_,e)=>grid.Columns=e.NewSize.Width<760 ? 2 : 3;
        var empty=Txt("",15,"Soft"); empty.Margin=new(28,18,28,18);
        var status=Txt("",13,"Warn");
        status.Margin=new(26,4,26,8);
        var tools=Row();
        tools.Margin=new(26,10,26,22);
        if (portReady && !browse)
        {
            tools.Children.Add(Btn(T("Open mods"),()=>{
                var path=Path.Combine(PortFolder(port),"mods"); Directory.CreateDirectory(path); Open(path);
            }));
            tools.Children.Add(Pill(T("Mod profiles"),()=>{profilesOpen=!profilesOpen;Go(page);},profilesOpen));
            tools.Children.Add(Pill(T("No mods"),()=>Change(()=>p.Safe=!p.Safe),p.Safe));
        }
        if (browse) Add(status);
        if (!browse && profilesOpen && portReady) Profiles(port,installed);
        Add(grid,empty);
        if (!browse) Add(status);
        if (tools.Children.Count > 0) Add(tools);

        void Filter()
        {
            var query=search.Text.Trim();
            if (browse) catalogQuery=query; else modQuery=query;
            status.Text=catalogFailed ? T("Catalog unavailable. Try refreshing.") :
                browse ? T("Native mods can run code. Only install packages you trust.") :
                p.Safe ? "LARP_NO_MODS = 1   ·   "+T("Disabled") : "";
            status.Visibility=status.Text.Length==0 ? Visibility.Collapsed : Visibility.Visible;
            grid.Children.Clear();
            var published=feed?.Mods.Where(m=>m.Category!="launchers").ToArray() ?? [];
            var local=installed.ToDictionary(m=>m.Id,StringComparer.OrdinalIgnoreCase);
            void Item(Plugin? mod,PortwatchMod? listing,bool official)
            {
                var name=official ? "GeroMod6" : listing?.Name ?? mod!.Id;
                if (listing!=null ? !listing.Matches(query,browse && catalogFilter!="" ? catalogFilter : null,null)
                    : (browse && catalogFilter!="") || !name.Contains(query,StringComparison.OrdinalIgnoreCase)) return;
                if (!browse && modFilter!="" && mod!.Enabled!=(modFilter=="on")) return;
                var description=official ? T("Built-in   /   Official AlaskaLauncher mod") : listing?.Description;
                if (string.IsNullOrWhiteSpace(description)) description=mod!=null ? T("Imported by you") : listing!.Author;
                var version=mod?.Version ?? (official ? bundle?.Version : listing?.Version);
                if (string.IsNullOrWhiteSpace(version) || version=="Local") version=mod!=null ? T("Local") : "—";
                bool on=mod?.Enabled==true;
                void Install()
                {
                    if (!portReady) { BrowseVersions(port);return; }
                    if (official) TaskRun("GeroMod6",token=>Task.Run(()=>TryBundle(port,true),token));
                    else if (listing?.CanCheckRelease==true) FetchMod(listing,port);
                    else if (mod!=null) Import(mod.Id);
                }
                var actions=Row();
                if (listing!=null)
                {
                    var link=ActionLink("↗  "+listing.Author,()=>Open(listing.ProjectUrl));
                    link.MaxWidth=124;link.ToolTip="Portwatch   "+string.Join("  ",listing.Reports.Select(r=>r.Label));
                    actions.Children.Add(link);
                }
                FrameworkElement control;
                if (browse)
                {
                    if (mod != null)
                    {
                        var installed=Btn(T("Installed"),()=>Go("Mods"));
                        installed.IsEnabled=!busy && !playing;
                        installed.Foreground=B("Mint");
                        installed.ToolTip=T("Mods");
                        control=installed;
                    }
                    else
                    {
                        var install=Btn(T("Install"),Install,true);
                        install.IsEnabled=!busy && !playing && (official ? available : listing?.CanCheckRelease==true);
                        if (!install.IsEnabled) install.ToolTip=T(official ? "No verified compatible GeroMod6 bundle available." : "No supported asset.");
                        ToolTipService.SetShowOnDisabled(install,true);
                        control=install;
                    }
                }
                else
                {
                    var toggle=Switch(on,name,()=>{
                        Edit();
                        if (official && !on && !GeroCompatible(port,Trusted())) throw new IOException("GeroMod6 / 1.0.2.1");
                        store.Toggle(mod!,mod!.Build ?? Build); Go(page);
                    });
                    toggle.IsEnabled=!busy && !playing && (!official || on || available);
                    toggle.ToolTip=T(on ? "Disable" : "Enable");
                    control=toggle;
                    var update=Btn(T("Update"),Install);
                    update.IsEnabled=!busy && !playing && (!official || available);
                    update.Padding=new(8,4,8,4);
                    actions.Children.Add(update);
                    if (!official && listing?.CanCheckRelease==true)
                        actions.Children.Add(IconButton("upload",T("Update from file"),()=>Import(mod!.Id)));
                }
                var label=TitleText(name,25);
                label.TextWrapping=TextWrapping.NoWrap;
                label.Effect=new System.Windows.Media.Effects.DropShadowEffect { BlurRadius=8,ShadowDepth=2 };
                var art=new Grid();
                art.Children.Add(new Viewbox { StretchDirection=StretchDirection.DownOnly,Child=label,Margin=new(12,10,12,16) });
                if (listing!=null)
                {
                    var stars=Txt("★  "+listing.Stars.ToString("N0"),12,"Ink",true);
                    stars.HorizontalAlignment=HorizontalAlignment.Right; stars.VerticalAlignment=VerticalAlignment.Bottom;
                    art.Children.Add(stars);
                }
                int scene=name.Aggregate(0,(value,c)=>(value*31+c)%12);
                var banner=Banner(scene,96,art);
                var detail=Txt(description,13,"Soft");
                detail.TextTrimming=TextTrimming.CharacterEllipsis;
                detail.MaxHeight=54;
                var line=Split(Stack(Txt(version,14,"Mint",true),detail),control);
                line.MinHeight=85; control.VerticalAlignment=VerticalAlignment.Center;
                UIElement footer=actions;
                if (!browse && !official)
                {
                    var delete=Btn(T("Delete"),()=>{
                        Edit();
                        if (DeleteModPrompt(mod!,name).ShowDialog()!=true) return;
                        store.Remove(mod!,confirmedBundle:official); Go(page);
                    });
                    delete.IsEnabled=!playing && !busy; delete.Foreground=B("Error");
                    delete.VerticalAlignment=VerticalAlignment.Bottom;
                    delete.Margin=new(0,3,0,3);delete.Padding=new(9,4,9,4);
                    footer=Split(actions,delete);
                }
                var copy=new Border { Padding=new(14,6,14,10),Child=Stack(line,footer) };
                var modCard=new Border { Background=B("Panel"), BorderBrush=on ? Accent : B("Edge"),
                    BorderThickness=new(1),CornerRadius=new(15),Margin=new(7),Child=Stack(banner,copy),
                    ToolTip=name+"\n"+description+"\n"+version };
                InteractiveCard(modCard,null,1.014,on ? Accent : B("Edge"));
                grid.Children.Add(modCard);
            }
            if (browse)
            {
                if (port is "LarpCity" or "Vodka" && bundle!=null) Item(local.GetValueOrDefault("GeroMod6"),null,true);
                foreach (var m in published) Item(local.GetValueOrDefault(m.Repo),m,false);
                foreach (var mod in installed.Where(m=>!m.BuiltIn && !published.Any(p=>p.Repo.Equals(m.Id,StringComparison.OrdinalIgnoreCase))))
                    Item(mod,null,false);
            }
            else foreach (var mod in installed)
                Item(mod,published.FirstOrDefault(m=>m.Repo.Equals(mod.Id,StringComparison.OrdinalIgnoreCase)),mod.BuiltIn);
            empty.Text=fetching && browse ? T("Loading…") : T("No matching mods.");
            empty.Visibility=grid.Children.Count==0 ? Visibility.Visible : Visibility.Collapsed;
        }
        modRefresh=Filter;
        if (feed==null && !catalogFailed && !fetching) RefreshCatalog();
        search.TextChanged+=(_,_)=>Filter();
        Filter();
    }
}
