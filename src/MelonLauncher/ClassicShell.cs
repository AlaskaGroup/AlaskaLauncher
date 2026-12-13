using System.Windows.Media.Imaging;

namespace MelonLauncher;

public partial class MainWindow
{
    static SolidColorBrush ColorBrush(string hex) => new((Color)ColorConverter.ConvertFromString(hex));
    static Brush Shade(string from, string to, double angle = 90) => new LinearGradientBrush(ColorBrush(from).Color, ColorBrush(to).Color, angle);
    void SwitchLayout(bool classic) => Change(() => { p.Classic = classic; p.Compact = !classic; });
    void LayoutMode()
    {
        var classic = p.Classic;
        foreach (var (name, hex) in new[] {
            ("ScrollThumb","#42424A"),("Ground","#101014"),("Panel","#1D1D23"),("Card","#16161B"),("Lift","#2A2A32"),("Edge","#292930"),
            ("Mint","#24B9FB"),("Soft","#ABB7CB"),("Mute","#919DB1"),("Good","#47D985"),("Warn","#FFCD44") })
        {
            if (classic) Resources[name] = ColorBrush(hex);
            else Resources.Remove(name);
        }
        TitleBar.Visibility = Identity.Visibility = classic ? Visibility.Visible : Visibility.Collapsed;
        Glow.Visibility = ModernHeader.Visibility = LogoLine.Visibility = classic ? Visibility.Collapsed : Visibility.Visible;
        Identity.Children.Clear();
        Pages.Margin = Rail.Margin = new(0,classic ? 38 : 0,0,0);
        RailBody.Margin = classic && !p.Compact ? new(15,0,15,0) : new(7,0,7,0);
        Rail.Background = classic ? new LinearGradientBrush(new GradientStopCollection {
            new(ColorBrush("#121217").Color,0), new(ColorBrush("#191724").Color,0.42),
            new(ColorBrush("#121217").Color,0.66), new(ColorBrush("#231824").Color,0.87), new(ColorBrush("#121217").Color,1)
        }, 62) : B("Rail");
        Rail.BorderBrush = B("Edge");
        Shell.Background = B("Ground");
        Viewport.Padding = classic ? new(24,22,18,22) : new(20,5,20,18);
    }

    TextBlock Heading(string name, double size = 24) => Txt(name,size,"Ink",true);
    TextBlock Glyph(string glyph,double size = 16)
    {
        var icon = Txt(glyph,size); icon.Margin = new(0); icon.FontFamily = new("Segoe MDL2 Assets");
        icon.HorizontalAlignment = HorizontalAlignment.Center; return icon;
    }
    Button IconButton(string glyph,string label,Action action)
    {
        var btn = Btn("", action); btn.ToolTip = label; btn.Content = Glyph(glyph);
        btn.Width = 36; btn.Height = 34; btn.Margin = new(0); btn.Padding = new(0);
        System.Windows.Automation.AutomationProperties.SetName(btn,label);
        return btn;
    }
    static Grid Columns(UIElement left, UIElement right, double first = 1, double second = 1, double gap = 16)
    {
        var grid = new Grid();
        foreach (var width in new[]{first, -gap, second})
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = width > 0 ? new(width,GridUnitType.Star) : new(-width) });
        Grid.SetColumn(right,2); grid.Children.Add(left); grid.Children.Add(right); return grid;
    }
    Border Rule(UIElement child, double padding = 10) => new() { BorderBrush = B("Edge"), BorderThickness = new(0,0,0,1), Padding = new(0,padding,0,padding), Child = child };
    Border Square(string icon) => new() { Child = Glyph(icon), CornerRadius = new(9), Background = B("Lift"), Width = 36, Height = 36,
        VerticalAlignment = VerticalAlignment.Center, Margin = new(0,0,14,0) };
    sealed class MenuSize : System.Windows.Data.IValueConverter
    {
        public object Convert(object value, Type type, object parameter, System.Globalization.CultureInfo culture)
            => Math.Floor((double)parameter * Math.Clamp(((double)value - 229) / 607, .74, 1));
        public object ConvertBack(object value, Type type, object parameter, System.Globalization.CultureInfo culture)
            => throw new NotSupportedException();
    }

    bool launchOpen = true;
    void ClassicShell(string route)
    {
        RailWidth.Width = new(p.Compact ? 68 : 256);
        string name = route switch {
            "Launch" => T("Larp Based"), "Backup" => T("Save Backup"), "Game" => T("Game settings"),
            "Catalog" => "Portwatch", _ => T(route)
        };
        SectionTitle.Text = "  -  " + name;
        var menu = IconButton("\uE700",p.Compact ? T("Expand") : T("Collapse"), () => Change(() => p.Compact = !p.Compact));
        menu.Background = Brushes.Transparent;
        var logo = new Image { Source = new BitmapImage(new Uri("pack://application:,,,/Assets/logo.png")), Width = 30, Margin = new(4,0,9,0) };
        var version = Txt("v" + ReleaseLine.Current,10,"Soft"); version.Margin = new(0);
        var brand = Heading("MelonLauncher",14); brand.Margin = new(0);
        var line = Row(logo,Stack(brand,version));
        Identity.Children.Add(Rule(p.Compact ? menu : Split(line,menu),13));
        void SizeToWindow(FrameworkElement element)
        {
            element.SetBinding(HeightProperty, new System.Windows.Data.Binding("ActualHeight")
            {
                Source = Shell, Converter = new MenuSize(), ConverterParameter = element.Height
            });
        }
        void Group(Panel parent,string title)
        {
            if (p.Compact) return;
            var text = Txt(title,11,"Soft"); text.Margin = new(6,3,12,0);
            var pair = new DockPanel();
            pair.Children.Add(text); pair.Children.Add(new Border { Background = B("Edge"), Height = 1, Margin = new(0,10,5,0), VerticalAlignment = VerticalAlignment.Center });
            pair.Height=35; SizeToWindow(pair); parent.Children.Add(pair);
        }
        void Link(Panel parent,string id,string text,string icon,bool nested=false,Action? click=null)
        {
            bool current = route == id || (id == "Mods" && route == "Catalog");
            var btn = Btn("",click ?? (() => Go(id)));
            btn.ToolTip = text; btn.Height = nested ? 32 : 34;
            SizeToWindow(btn);
            btn.Background = current ? B("Lift") : Brushes.Transparent;
            btn.Padding = new(0); btn.Margin = new(nested && !p.Compact ? 20 : 0,2,0,2);
            btn.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            var content = new DockPanel();
            content.Children.Add(new Border { Width=3, Height=16, CornerRadius=new(2), Background=current ? Accent : Brushes.Transparent, VerticalAlignment=VerticalAlignment.Center });
            var symbol = Glyph(icon,15); symbol.Width = p.Compact ? 42 : 32;
            if (!nested || p.Compact) content.Children.Add(symbol);
            if (!p.Compact)
            {
                var label = Txt(text,13,current ? "Ink" : "Soft",true);
                label.Margin = new(nested ? 10 : 6,0,4,0);
                if (click != null)
                {
                    var arrow = Glyph(launchOpen ? "\uE70E" : "\uE70D",11);
                    arrow.Margin = new(0,0,14,0);
                    DockPanel.SetDock(arrow,Dock.Right); content.Children.Add(arrow);
                }
                content.Children.Add(label);
            }
            btn.Content = content;
            System.Windows.Automation.AutomationProperties.SetName(btn,text);
            parent.Children.Add(btn);
        }
        Group(Nav,T("General"));
        Link(Nav,"Home",T("Home"),"\uE80F");
        Link(Nav,"Changelog",T("Release notes"),"\uE8A5");
        Group(Nav,T("Play"));
        if (!p.Compact) Link(Nav,"",T("Launch"),"\uE768",click:()=>{launchOpen=!launchOpen;Go(page);});
        if (launchOpen || p.Compact)
        {
            Link(Nav,"Launch",T("Larp Based"),"\uE768",true);
            Link(Nav,"Versions",T("Versions"),"\uE896",true);
        }
        Group(Nav,T("Library"));
        Link(Nav,"Saves",T("Saves"),"\uE74E");
        Link(Nav,"Backup",T("Save Backup"),"\uE81C");
        Link(Nav,"Mods",T("Mods"),"\uE74C");
        Link(Nav,"Folders",T("Folders"),"\uE8B7");
        Link(Nav,"Tools",T("Tools"),"\uE90F");
        Link(Nav,"Game",T("Game settings"),"\uE7F4");
        Link(Nav,"Keys",T("Keys & mouse"),"\uE765");
        Group(Footer,T("More"));
        Link(Footer,"Downloads",T("Downloads"),"\uE896");
        Link(Footer,"Settings",T("Settings"),"\uE713");
        var quit = IconButton("\uE7E8",T("Exit"),Close); quit.Background = Brushes.Transparent;
        var github = ActionLink("GitHub  ↗", () => Open("https://github.com/samudinnye/MelonLauncher"));
        var language = Btn("◎   "+p.Language.ToUpperInvariant(),()=>Go("Settings"));
        language.Tag="pill"; language.Padding=new(12,4,12,4);
        Footer.Children.Add(new Border { Child = p.Compact ? quit : Split(Row(github,language),quit), BorderBrush=B("Edge"),
            BorderThickness=new(0,1,0,0), Padding=new(0,9,0,4), Margin=new(0,9,0,0) });
        if (route is "Keys" or "Tools" or "Downloads" or "Changelog" or "Versions" or "Welcome") Add(Heading(name));
    }
}
