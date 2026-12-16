namespace AlaskaLauncher;

public partial class MainWindow
{
    Button Switch(bool value,string label,Action toggle)
    {
        var b = Btn("",toggle);
        b.Width=42;b.Height=24;b.Tag="switch";b.Padding=new(2);
        b.HorizontalContentAlignment=value ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        b.Background=value ? B("Primary") : ColorBrush("#50586B");
        b.Content=new System.Windows.Shapes.Ellipse { Width=18,Height=18,Fill=Brushes.White };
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
        var tabs=SideMenu;
        void Section(string title,params UIElement[] options)
        {
            var heading=Heading(title,17); heading.Margin=new(3,10,0,4);
            var button=Pill(title,()=>Viewport.ScrollToVerticalOffset(heading.TranslatePoint(new Point(), Body).Y),false);
            button.Tag=null; button.HorizontalContentAlignment=HorizontalAlignment.Left;
            button.Padding=new(10,6,10,6);
            button.Background=tabs.Children.Count==0 ? B("Primary") : Brushes.Transparent; button.BorderBrush=Brushes.Transparent;
            button.Foreground=tabs.Children.Count==0 ? Brushes.White : B("Soft"); button.FontWeight=FontWeights.SemiBold;
            tabs.Children.Add(button);
            button.Click+=(_,_)=>{
                foreach(var item in tabs.Children.OfType<Button>())
                {
                    item.Background=item==button ? B("Primary") : Brushes.Transparent;
                    item.Foreground=item==button ? Brushes.White : B("Soft");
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
            Option("language",T("Launcher language"),ChoiceButton(langs.Single(x=>x.Item1==p.Language).Item2,langs,v=>Change(()=>p.Language=v))),
            Option("maximize",T("Interface size"),Row(pct,scale)),
            Option("window-maximize",T("Start maximized"),Switch(p.Maximized,T("Start maximized"),()=>Change(()=>p.Maximized=!p.Maximized))),
            Option("user",T("Local profile"),Row(profile,Btn(T("Save"),()=>{
                if(!System.Text.RegularExpressions.Regex.IsMatch(profile.Text.Trim(),@"^[\p{L}\p{N} _.-]{1,24}$")) throw new ArgumentException(T("Enter a valid player name."));
                Change(()=>p.Name=profile.Text.Trim());
            }))));
        Section("Discord", DiscordSettings());
        Section(T("Game"),
            Option("folder",T("Game folder"),Btn(T("Browse folder"),()=>GamePath(Folder())),GameOk?p.Game:T("Select your own unpacked game.")),
            Option("terminal",T("Game executable"),Btn(T("Select game EXE"),()=>GamePath(Path.GetDirectoryName(Pick("Game|game_scarlett_master.exe")))),GameOk?GameExe:"game_scarlett_master.exe"),
            Option("magnifying-glass",T("Find games automatically"),Btn(T("Setup"),()=>Go("Welcome"))),
            Option("gamepad","HDR",Switch(p.Hdr,"HDR",()=>Change(()=>p.Hdr=!p.Hdr)),T("HDR10 output requires Windows HDR.")));
        Section(T("Runners & storage"),
            Option("language","LarpCity",Row(Btn(T("Locate"),Locate),Btn(T("Manage"),()=>Go("Launch"))),Installed?Runner:T("Not installed")),
            Option("folder",T("Data folder"),Btn(T("Open"),()=>{Directory.CreateDirectory(Root);Open(Root);}),Root),
            Option("clock-rotate-left",T("Automatic backups"),Switch(p.AutoSave,T("Automatic backups"),()=>Change(()=>p.AutoSave=!p.AutoSave))),
            Option("clock",T("Automatic backup interval"),ChoiceButton(p.Minutes+" min",new[]{5,10,15,30,60}.Select(i=>(i.ToString(),i+" min")),v=>Change(()=>p.Minutes=int.Parse(v)))),
            Option("puzzle-piece",T("Disable all mods"),Switch(p.Safe,T("Disable all mods"),()=>Change(()=>p.Safe=!p.Safe))));
        updateControls = Row();
        Section(T("Launcher updates"),
            Option("rotate","AlaskaLauncher   v"+ReleaseLine.Current,Btn(T("Release notes"),()=>Go("Changelog"))),
            Option("rotate",T("Check on startup"),Switch(p.CheckLauncherUpdates,T("Check on startup"),()=>Change(()=>p.CheckLauncherUpdates=!p.CheckLauncherUpdates))),
            Option("download",T("Download updates automatically"),Switch(p.DownloadLauncherUpdates,T("Download updates automatically"),()=>Change(()=>p.DownloadLauncherUpdates=!p.DownloadLauncherUpdates))),
            Option("rotate",T("Install updates automatically on exit"),Switch(p.InstallLauncherUpdates,T("Install updates automatically on exit"),()=>Change(()=>p.InstallLauncherUpdates=!p.InstallLauncherUpdates))),
            updateControls);
        RefreshUpdateControls();
        Updates();
        Section(T("Launch options"),Option("screwdriver-wrench",T("Hardware"),Btn(T("Tools"),()=>Go("Tools")),Hardware()));
        LaunchEditor();

        Add(Logo(260));
        Add(Txt("AlaskaLauncher · Samudinnye & Contributors",12,"Mute"));
    }

    Border FolderCard(params (string name,string path)[] items)
    {
        var list=Stack(Heading(T("Folders"),20));
        foreach(var (name,path) in items)
        {
            bool exists=Directory.Exists(path);
            var open=IconButton("folder",T("Open folder"),()=>Open(path));open.IsEnabled=exists;open.Background=Brushes.Transparent;
            var dot=Txt("●",10,exists?"Good":"Mute"); var title=Heading(name,13);
            var label=Txt(path,12,"Soft");label.FontFamily=new("Consolas");
            var lines=Stack(Split(Row(dot,title),open),label);
            if(!exists)lines.Children.Add(Txt(T("Folder not found"),12,"Warn"));
            list.Children.Add(Rule(lines,12));
        }
        var box=Card(list);box.VerticalAlignment=VerticalAlignment.Top;
        return box;
    }
    void SavesList()
    {
        var port = SavesPortChoice;
        var savesPath = PortSavesPath(port);
        var bar=Row(Btn(T("Refresh"),()=>Go(page)),Btn(T("Import"),()=>{if(Pick("ZIP|*.zip") is { } path)Restore(path, port);}));
        var entries=new System.Windows.Controls.Primitives.UniformGrid { Columns=2 };
        entries.SizeChanged+=(_,e)=>entries.Columns=e.NewSize.Width<620 ? 1 : 2;
        var scan = Directory.Exists(savesPath) ? SaveScanner.Scan(savesPath) : null;
        var targets = InstalledPorts().Where(x => x != port).ToList();
        if (targets.Count > 0)
        {
            var migrate = ChoiceButton(T("Migrate…"), targets.Select(x => (x, PortTitle(x))), target => MigrateSaves(port, target));
            migrate.Width=150;
            migrate.Padding=new(12,7,12,7);
            migrate.Margin=new(0,4,0,4);
            migrate.IsEnabled=scan?.HasSaves == true;
            bar.Children.Add(migrate);
        }
        if (scan?.HasSaves == true)
            bar.Children.Add(Btn(T("Back up"),()=>TaskRun("ZIP",token=>Task.Run(()=>Backup(true, port),token)),true));
        var ports = Row();
        foreach (var choice in SavePorts())
        {
            var pill = Pill(PortTitle(choice), () => Change(() => p.SavesPort = choice), choice == port);
            pill.Margin = new(0,3,6,3);
            ports.Children.Add(pill);
        }
        var slots = (scan?.Slots ?? []).ToLookup(slot => slot.Container, StringComparer.OrdinalIgnoreCase);
        var names = Enumerable.Range(0,16).Select(i => $"SARC{i:D4}")
            .Union(slots.Select(group => group.Key),StringComparer.OrdinalIgnoreCase);
        foreach (var id in names)
        {
            string label = id == "SARC0015" ? T("Autosave") : id;
            foreach (var slot in slots[id].DefaultIfEmpty())
            {
                var title = slot == null ? label : slot.Title;
                var detail = slot == null ? T("Empty slot") : SaveScanner.FormatProgress(slot.Progress);
                var row = new DockPanel { MinHeight = 48 };
                row.Children.Add(Square("floppy-disk"));
                var info = Stack(Heading(title,13));
                if (slot != null) info.Children.Add(Txt(label+"    "+slot.SavedAtUtc.ToLocalTime().ToString("g"),12,"Soft"));
                info.VerticalAlignment = VerticalAlignment.Center;
                row.Children.Add(Split(info,Txt(detail,13,slot == null ? "Mute" : "Mint")));
                entries.Children.Add(new Border { Background=B("Card"),BorderBrush=slot==null ? B("Edge") : Accent,
                    BorderThickness=new(1),CornerRadius=new(10),Margin=new(4),Padding=new(12,6,8,6),Child=row });
            }
        }
        var pane=Card(Split(Row(Heading(PortTitle(port),20),ports),bar),
            Txt(string.Format(T("Local saves and backups for {0}."),PortTitle(port)),13,"Soft"),entries);
        Add(Columns(pane,FolderCard((T("Saves"),savesPath),(T("Backup history"),Path.Combine(Root,"backups","saves"))),2.2,1));
        BackupPage(port);
    }
}
