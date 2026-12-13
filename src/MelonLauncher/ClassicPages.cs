namespace MelonLauncher;

public partial class MainWindow
{
    Button Switch(bool value,string label,Action toggle)
    {
        var b = Btn("",toggle);
        b.Width=40;b.Height=20;b.Tag="pill";b.Padding=new(4,0,4,0);
        b.HorizontalContentAlignment=value ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        b.Background=ColorBrush(value ? "#107DD9" : "#404048");
        b.Content=new System.Windows.Shapes.Ellipse { Width=12,Height=12,Fill=Brushes.White };
        b.ToolTip=label;
        System.Windows.Automation.AutomationProperties.SetName(b,label);
        return b;
    }
    DockPanel Option(string glyph,string title,UIElement control,string? hint=null)
    {
        var row=new DockPanel(); row.Children.Add(Square(glyph));
        var lines=Stack(Heading(title,13)); lines.VerticalAlignment=VerticalAlignment.Center;
        if(!string.IsNullOrEmpty(hint))lines.Children.Add(Txt(hint,12,"Soft"));
        row.Children.Add(lines);
        var right=new Border { VerticalAlignment=VerticalAlignment.Center, Child=control };
        var pair=Split(row,right); pair.MinHeight=58;
        return pair;
    }
    void ClassicSettings()
    {
        Add(Heading(T("Settings")),Txt(T("Configure game files, storage and launcher preferences."),13));
        var tabs=Row(); tabs.Margin=new(0,7,0,5); Add(tabs);
        void Section(string title,params UIElement[] options)
        {
            var heading=Heading(title,13); heading.Margin=new(3,18,0,4);
            var button=Pill(title,()=>Viewport.ScrollToVerticalOffset(heading.TranslatePoint(new Point(), Body).Y),false);
            button.Background=tabs.Children.Count==0 ? ColorBrush("#103349") : Brushes.Transparent; button.BorderBrush=B("Edge");
            button.Foreground=tabs.Children.Count==0 ? Accent : B("Ink"); button.FontWeight=FontWeights.SemiBold;
            tabs.Children.Add(button);
            button.Click+=(_,_)=>{
                foreach(Button item in tabs.Children)
                {
                    item.Background=item==button ? ColorBrush("#103349") : Brushes.Transparent;
                    item.Foreground=item==button ? Accent : B("Ink");
                }
            };
            var box=Card(options); box.Padding=new(20,9,16,9);
            Add(heading,box);
        }
        var langs=new[]{("en","English"),("de","Deutsch"),("hu","Magyar")};
        var scale=new Slider { Minimum=.5,Maximum=1,TickFrequency=.05,IsSnapToTickEnabled=true,Value=p.Scale,Width=250 };
        var pct=Txt(p.Scale.ToString("P0"),12,"Soft");
        scale.ValueChanged+=(_,_)=>pct.Text=scale.Value.ToString("P0");
        void ApplyScale()
        {
            if (Math.Abs(p.Scale-scale.Value)>.001) Change(()=>p.Scale=scale.Value);
        }
        scale.PreviewMouseLeftButtonUp+=(_,_)=>ApplyScale();
        scale.KeyUp+=(_,_)=>ApplyScale();
        var profile=new TextBox { Text=p.Name,Width=175,MaxLength=24 };
        Section(T("General"),
            Option("\uE774",T("Launcher language"),ChoiceButton(langs.Single(x=>x.Item1==p.Language).Item2,langs,v=>Change(()=>p.Language=v))),
            Option("\uE9A6",T("Interface size"),Row(pct,scale)),
            Option("\uE740",T("Start maximized"),Switch(p.Maximized,T("Start maximized"),()=>Change(()=>p.Maximized=!p.Maximized))),
            Option("\uE771",T("Local profile"),Row(profile,Btn(T("Save"),()=>{
                if(!System.Text.RegularExpressions.Regex.IsMatch(profile.Text.Trim(),@"^[\p{L}\p{N} _.-]{1,24}$")) throw new ArgumentException(T("Enter a valid player name."));
                Change(()=>p.Name=profile.Text.Trim());
            }))),
            Option("\uE790",T("Appearance"),ChoiceButton(T("Classic"),[("classic",T("Classic")),("modern",T("modern"))],v=>SwitchLayout(v=="classic"))));
        Section("Discord", DiscordSettings());
        Section(T("Game"),
            Option("\uE8B7",T("Game folder"),Btn(T("Browse folder"),()=>GamePath(Folder())),GameOk?p.Game:T("Select your own unpacked game.")),
            Option("\uE756",T("Game executable"),Btn(T("Select game EXE"),()=>GamePath(Path.GetDirectoryName(Pick("Game|game_scarlett_master.exe")))),GameOk?GameExe:"game_scarlett_master.exe"),
            Option("\uE721",T("Find games automatically"),Btn(T("Setup"),()=>Go("Welcome"))),
            Option("\uE7F4","HDR",Switch(p.Hdr,"HDR",()=>Change(()=>p.Hdr=!p.Hdr)),T("HDR10 output requires Windows HDR.")));
        Section(T("Runners & storage"),
            Option("\uE774","LarpCity",Row(Btn(T("Locate"),Locate),Btn(T("Manage"),()=>Go("Launch"))),Installed?Runner:T("Not installed")),
            Option("\uE8B7",T("Data folder"),Btn(T("Open"),()=>{Directory.CreateDirectory(Root);Open(Root);}),Root),
            Option("\uE81C",T("Automatic backups"),Switch(p.AutoSave,T("Automatic backups"),()=>Change(()=>p.AutoSave=!p.AutoSave))),
            Option("\uE823",T("Automatic backup interval"),ChoiceButton(p.Minutes+" min",new[]{5,10,15,30,60}.Select(i=>(i.ToString(),i+" min")),v=>Change(()=>p.Minutes=int.Parse(v)))),
            Option("\uE74C",T("Disable all mods"),Switch(p.Safe,T("Disable all mods"),()=>Change(()=>p.Safe=!p.Safe))));
        Section(T("Launcher updates"),Option("\uE895","MelonLauncher   v"+ReleaseLine.Current,Btn(T("Release notes"),()=>Go("Changelog"))));
        Updates();
        Section(T("Launch options"),Option("\uE90F",T("Hardware"),Btn(T("Tools"),()=>Go("Tools")),Hardware()));
        LaunchEditor();
        Add(Txt("AmericasLauncher · isaac-btw & contributors · 7236fbed",12,"Mute"));
    }

    Border FolderCard(params (string name,string path)[] items)
    {
        var list=Stack(Heading(T("Folders"),20));
        foreach(var (name,path) in items)
        {
            bool exists=Directory.Exists(path);
            var open=IconButton("\uE8B7",T("Open folder"),()=>Open(path));open.IsEnabled=exists;open.Background=Brushes.Transparent;
            var dot=Txt("●",10,exists?"Good":"Mute"); var title=Heading(name,13);
            var label=Txt(path,12,"Soft");label.FontFamily=new("Consolas");
            var lines=Stack(Split(Row(dot,title),open),label);
            if(!exists)lines.Children.Add(Txt(T("Folder not found"),12,"Warn"));
            list.Children.Add(Rule(lines,12));
        }
        var box=Card(list);box.VerticalAlignment=VerticalAlignment.Top;
        return box;
    }
    void FoldersPage()
    {
        Add(Split(Heading(T("Folders")),IconButton("\uE72C",T("Refresh"),()=>Go(page))));
        var list=Stack();
        foreach(var (name,path) in new[]{("LarpCity",Runner),(T("Game folder"),p.Game),(T("Saves"),Saves),(T("Mods"),Path.Combine(Runner,"mods")),
            (T("Save Backup"),Path.Combine(Root,"backups","saves")),(T("Downloads"),Path.Combine(Root,"downloads")),(T("Data folder"),Root)})
        {
            bool exists=Directory.Exists(path);
            var controls=Row();
            if(name=="LarpCity") controls.Children.Add(ActionLink(T("Add local folder"),Locate));
            if(name==T("Game folder")) controls.Children.Add(ActionLink(T("Browse folder"),()=>GamePath(Folder())));
            var open=ActionLink(T("Open folder"),()=>Open(path));open.IsEnabled=exists;controls.Children.Add(open);
            controls.VerticalAlignment=VerticalAlignment.Center;
            var info=Stack(Row(Txt("●",11,exists?"Good":"Warn"),Heading(name,13)),
                Txt(exists?path:T("Folder not found"),12,exists?"Soft":"Warn"));
            list.Children.Add(Rule(Split(info,controls),10));
        }
        Add(Card(list));
    }
    void SavesList()
    {
        Add(Heading(T("Saves")),Txt(T("Local saves and backups for LarpCity."),13));
        var bar=Row(Btn(T("Refresh"),()=>Go(page)),Btn(T("Import"),()=>{if(Pick("ZIP|*.zip") is { } path)Restore(path);}),Btn(T("Save Backup"),()=>Go("Backup")));
        var entries=Stack();
        if(Directory.Exists(Saves))
        {
            var scan=SaveScanner.Scan(Saves);
            if(scan.HasSaves)bar.Children.Add(Btn(T("Back up"),()=>TaskRun("ZIP",token=>Task.Run(()=>Backup(true),token)),true));
            foreach(var s in scan.Slots)
                entries.Children.Add(Option("\uE74E",s.Title,Txt(SaveScanner.FormatProgress(s.Progress)),s.Container+"    "+s.SavedAtUtc.ToLocalTime().ToString("g")));
        }
        if(entries.Children.Count==0) entries.Children.Add(Txt(T("No saves found."),14,"Soft"));
        var pane=Card(Heading("LarpCity",20),bar,new Border { Child=entries,Background=B("Card"),Padding=new(16),Margin=new(0,14,0,0),CornerRadius=new(10) });
        Add(Columns(pane,FolderCard((T("Saves"),Saves),(T("Save Backup"),Path.Combine(Root,"backups","saves"))),2.2,1));
    }
    void ModList()
    {
        Add(Split(Heading(T("Mods")),Btn(T("Browse Portwatch mods"),()=>Go("Catalog"),true)));
        var mods=Installed?ModsStore.List():[];
        var rows=Stack(Heading(T("Mod manager"),20),
            new Border { Background=ColorBrush("#40282F"),Padding=new(13),Margin=new(0,10,0,10),CornerRadius=new(10),
                Child=Txt("⚠    "+T("Native mods can run code. Only install packages you trust."),13,"Error",true) },
            Row(Btn(T("Import mod"),()=>{if(Installed)Import();else Go("Versions");}),Btn(T("No mods"),()=>Change(()=>p.Safe=!p.Safe),p.Safe)));
        var builtin=mods.FirstOrDefault(x=>x.BuiltIn);
        if(builtin==null)
        {
            var install=Btn(T("Install"),()=>TaskRun("GeroMod6",token=>Task.Run(()=>TryBundle(true),token)),true);
            install.IsEnabled=Compatible(Trusted());
            rows.Children.Add(Rule(Option("\uE74C","GeroMod6   ·   F12",install,install.IsEnabled ? T("Not installed") : T("No verified compatible GeroMod6 bundle available."))));
        }
        foreach(var mod in mods.OrderByDescending(m=>m.BuiltIn))
        {
            var actions=Row(Switch(mod.Enabled,mod.Id,()=>{
                Edit();
                if(mod.BuiltIn && !mod.Enabled && !Compatible(Trusted())) throw new IOException(T("No compatible bundle."));
                ModsStore.Toggle(mod,Build);Go(page);
            }));
            if(!mod.BuiltIn)
            {
                actions.Children.Add(Btn(T("Update from file"),()=>Import(mod.Id)));
                actions.Children.Add(Btn(T("Uninstall"),()=>{Edit();if(Ask(T("Remove ")+mod.Id+"?")){ModsStore.Remove(mod);Go(page);}}));
            }
            rows.Children.Add(Rule(Option("\uE74C",mod.Id,actions,mod.Version+"   ·   "+string.Join(", ",mod.Files.Keys))));
        }
        if(feed==null && !catalogFailed && !fetching) RefreshCatalog();
        if(feed!=null)
            foreach(var item in feed.Mods.Where(x=>x.CanCheckRelease && mods.All(m=>m.Id!=x.Repo)).Take(6))
            {
                var links=Row(ActionLink("Portwatch ↗",()=>Open(item.ProjectUrl)),Btn(T("Check releases"),()=>{if(Installed)FetchMod(item);else Go("Versions");},true));
                rows.Children.Add(Rule(Stack(Heading(item.Name,16),Txt(item.Description,13,"Soft"),links),14));
            }
        else rows.Children.Add(Txt(fetching ? "Portwatch …" : T("Catalog unavailable. Try refreshing."),13,"Soft"));
        Add(Columns(Card(rows),FolderCard((T("Mods"),Path.Combine(Runner,"mods")),(T("Mod profiles"),Path.Combine(Runner,".melon-mods"))),2.2,1));
        if(Installed)Profiles(mods);
    }
}
