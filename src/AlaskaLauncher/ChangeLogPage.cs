namespace AlaskaLauncher;

public partial class MainWindow
{
    void ChangeLogPage()
    {

        (string version, string note)[] entries =
        [
            ("0.3.0", T("Resolution, image previews, a working GeroMod6 weather menu, persistent favourites and automatic Vehicle Forge projects.")),
            ("0.2.0", T("A new release with new ports, a refreshed interface and a built-in console.")),
            ("0.1.0", T("First development build")),
        ];
        var list=Stack();
        list.VerticalAlignment=VerticalAlignment.Bottom;
        var timeline=new Grid();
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
            var dot=new System.Windows.Shapes.Ellipse { Width=9,Height=9,HorizontalAlignment=HorizontalAlignment.Center };
            var marker=new Grid();
            marker.RowDefinitions.Add(new RowDefinition { Height=new GridLength(1,GridUnitType.Star) });
            marker.RowDefinitions.Add(new RowDefinition { Height=GridLength.Auto });
            marker.RowDefinitions.Add(new RowDefinition { Height=new GridLength(1,GridUnitType.Star) });
            if (index>0)
            {
                var up=new Border { Width=2,Background=B("Edge"),HorizontalAlignment=HorizontalAlignment.Center };
                Grid.SetRow(up,0); marker.Children.Add(up);
            }
            Grid.SetRow(dot,1); marker.Children.Add(dot);
            if (index<entries.Length-1)
            {
                var down=new Border { Width=2,Background=B("Edge"),HorizontalAlignment=HorizontalAlignment.Center };
                Grid.SetRow(down,2); marker.Children.Add(down);
            }
            items.Add((button,dot,section));
            list.Children.Add(Columns(marker,button,-22,1,0));
            section.Children.Add(Rule(Heading("v"+version+(index==0 ? "   ·   "+T("Installed") : ""),22),10));
            var copy=Txt(note,16,"Ink",true);
            copy.Margin=new(0,12,0,6);
            section.Children.Add(copy);
            if (version=="0.3.0")
            {
                foreach (var feature in new[]{
                    "Resolution now takes effect at launch: VODKA receives LARP_RESOLUTION, while sizes outside its list (including 2560x1080) use the built-in ultrawide patches. The shared port selector also sets the port Play starts.",
                    "GeroMod6 weather presets use the tested native call and work; Clear skies, Sunny, Overcast, Fog, Rain, Thunderstorm and Hurricane are available.",
                    "GeroMod6 favourites are saved to settings.ini and restored on the next launch.",
                    "Infinite ammo now also covers grenades and throwables, launchers and the Proximity Mine.",
                    "GeroMod6 clothing previews are images instead of a 3D character; custom vehicle cards have front views.",
                    "The bundled GeroMod6-VehicleForge-Local source projects are installed and updated automatically in Vehicle Forge's Projects folder.",
                    "Native mods are installed only in the selected port's mods folder; large packages work, the main release asset is chosen automatically and the false custom-setup error is gone.",
                    "Since 0.2.0: Menyoo DX12 and 4PlayersCoop install automatically, GeroMod6 gets the Vodka in-frame overlay, game intro and launcher splash can be skipped, and the game window has its own icon and caption.",
                    "Also included: game version detection (PE and MicrosoftGame.Config), mod update offers only for newer versions, and the shared, remembered port selection."})
                    section.Children.Add(Txt("•   " + T(feature), 14, "Soft"));
            }
            if (version=="0.2.0")
            {
                foreach (var feature in new[]{
                    "New ports: Vodka and VIctory Bogdy.",
                    "Vodka installs its required runtimes automatically.",
                    "Reworked home, version manager, mods, saves and Discord Rich Presence.",
                    "Rounded, fixed-size window with an output console on the Versions page.",
                    "Launcher updates, setup wizard and the NVIDIA shader heap fix."})
                    section.Children.Add(Txt("•   " + T(feature), 14, "Soft"));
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
            timeline.MinHeight=body.Height;
            items[^1].section.MinHeight=body.Height-20;
        }
        body.Loaded+=(_,_)=>{Fit(); Highlight(0);};
        void Resize(object sender, SizeChangedEventArgs args)=>Fit();
        Viewport.SizeChanged+=Resize;
        body.Unloaded+=(_,_)=>Viewport.SizeChanged-=Resize;
        Add(body);
    }
}
