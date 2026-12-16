namespace AlaskaLauncher;

public partial class MainWindow
{
    void ChangeLogPage()
    {

        (string version, string note)[] entries =
        [
            (ReleaseLine.Current, T("NVIDIA shader heap fix for LarpCity and Series S by default.")),
            ("0.1.21", T("Rounded window corners, a fixed size, a still home banner and a thicker scrollbar.")),
            ("0.1.20", T("Full-width banners now reach the window edge.")),
            ("0.1.19", T("Three-port selector, VIctory Bogdy support and smoother animations.")),
            ("0.1.18", T("Unified page headers and centered version cards.")),
            ("0.1.17", T("Full-width banners and alternative LarpCity packages.")),
            ("0.1.16", T("Mod cards, a separate catalog and a scrollable changelog.")),
            ("0.1.15", T("New home, version carousel and release timeline.")),
            ("0.1.14", "Discord Rich Presence   ·   " + T("Idling in the launcher")),
            ("0.1.13", T("New installation dialog, improved switches and quieter game startup.")),
            ("0.1.12", T("Setup installs AlaskaLauncher in Program Files.")),
            ("0.1.11", T("Setup checks write access before installing.")),
            ("0.1.10", T("Manage separate LarpCity builds and use one game path.")),
            ("0.1.9", T("Collapsible sidebar and dedicated setup folder.")),
            ("0.1.8", T("New home, animated startup logo and setup wizard.")),
            ("0.1.7", T("Launcher update checks, new banners and a compact startup logo.")),
            ("0.1.6", T("Game window title and missing mod alerts.")),
            ("0.1.5", T("Blue Classic layout, mod cards and all save slots.")),
            ("0.1.4", T("Built-in Discord integration and a single Windows package.")),
            ("0.1.3", T("Discord activity for launcher and game sessions.")),
            ("0.1.2", T("Classic layout with Quick Play, folder management and a new settings page.")),
            ("0.1.1", T("New layout, formatted release notes and three languages.")),
            ("0.1.0", T("First development build")),
        ];
        var list=Stack();
        var timeline=new Grid();
        timeline.Children.Add(new Border { Background=B("Edge"), Width=2, HorizontalAlignment=HorizontalAlignment.Left,
            Margin=new(10,18,0,18) });
        timeline.Children.Add(list);
        var detail=Stack();
        var notes=new ScrollViewer { Content=detail,VerticalScrollBarVisibility=ScrollBarVisibility.Auto };
        var rail=new ScrollViewer { Content=timeline,VerticalScrollBarVisibility=ScrollBarVisibility.Auto };
        var items=new List<(Button button,System.Windows.Shapes.Ellipse dot,StackPanel section)>();
        int selected=-1;
        void Highlight(int index)
        {
            if (index==selected) return;
            selected=index;
            for (int i=0;i<items.Count;i++)
            {
                items[i].button.Background=i==index ? B("Primary") : Brushes.Transparent;
                items[i].dot.Fill=i==index ? Accent : B("Mute");
            }
            var button=items[index].button;
            var y=button.TranslatePoint(new Point(),timeline).Y;
            if (y<rail.VerticalOffset) rail.ScrollToVerticalOffset(y);
            else if (y+button.ActualHeight>rail.VerticalOffset+rail.ViewportHeight)
                rail.ScrollToVerticalOffset(y+button.ActualHeight-rail.ViewportHeight);
        }
        foreach (var (version,note) in entries)
        {
            var section=Stack();
            int index=items.Count;
            var button=Btn("v"+version,()=>notes.ScrollToVerticalOffset(section.TranslatePoint(new Point(),detail).Y));
            button.Margin=new(6,1,6,1);button.Height=35;button.Padding=new(8,0,8,0);
            var dot=new System.Windows.Shapes.Ellipse { Width=9,Height=9 };
            items.Add((button,dot,section));
            list.Children.Add(Columns(dot,button,-22,1,0));
            section.Children.Add(Rule(Heading("v"+version+(index==0 ? "   ·   "+T("Installed") : ""),22),10));
            var copy=Txt(note,16,"Ink",true);
            copy.Margin=new(0,12,0,6);
            section.Children.Add(copy);
            if (version=="0.1.15")
            {
                foreach (var feature in new[]{"Supported ports","Versions","Changelog"})
                    section.Children.Add(Txt("•   "+T(feature)+"    —    "+T(feature switch {
                        "Supported ports"=>"Check the latest LarpCity and Vodka releases.",
                        "Versions"=>"Use the arrows to choose a build. Open the menu for updates and removal.",
                        _=>"Select a version on the timeline to see its changes."}),14,"Soft"));
            }
            if (version=="0.1.0") section.Children.Add(Txt(T("LarpCity library, game settings, controls, local mods and rotating save backups.")));
            section.Margin=new(0,0,20,20);
            detail.Children.Add(section);
        }
        notes.ScrollChanged+=(_,_)=>{
            int index=items.FindLastIndex(item=>item.section.TranslatePoint(new Point(),detail).Y<=notes.VerticalOffset+1);
            Highlight(Math.Max(0,index));
        };
        var body=Columns(rail,notes,-154,1,32);
        body.Margin=new(30,18,18,14);
        void Fit()
        {
            body.Height=Math.Max(210,Viewport.ActualHeight-32);
            items[^1].section.MinHeight=body.Height-20;
        }
        body.Loaded+=(_,_)=>{Fit(); Highlight(0);};
        void Resize(object sender, SizeChangedEventArgs args)=>Fit();
        Viewport.SizeChanged+=Resize;
        body.Unloaded+=(_,_)=>Viewport.SizeChanged-=Resize;
        Add(body);
    }
}
