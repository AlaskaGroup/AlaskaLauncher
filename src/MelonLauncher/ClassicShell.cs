using System.Windows.Media.Imaging;

namespace MelonLauncher;

public partial class MainWindow
{
    static SolidColorBrush ColorBrush(string hex) => new((Color)ColorConverter.ConvertFromString(hex));
    static Brush Shade(string from, string to, double angle = 90) => new LinearGradientBrush(ColorBrush(from).Color, ColorBrush(to).Color, angle);
    void LayoutMode()
    {
        Identity.Children.Clear();
        Pages.Margin = Rail.Margin = new(0,38,0,0);
        RailBody.Margin = p.Compact ? new(7,0,7,0) : new(15,0,15,0);
        Rail.Background = Shade("#101F37","#081225",70);
        Rail.BorderBrush = B("Edge");
        Shell.Background = B("Ground");
        Viewport.Padding = new(24,22,18,22);
    }

    TextBlock Heading(string name, double size = 24) => size >= 20 ? TitleText(name,size + 7) : Txt(name,size,"Ink",true);
    Viewbox Glyph(string glyph,double size = 16) => new()
    {
        Height = size, Width = size,
        VerticalAlignment = VerticalAlignment.Center,
        Child = new System.Windows.Shapes.Path { Data = (Geometry)FindResource("fa-" + glyph), Fill = Accent }
    };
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


    void ClassicShell(string route)
    {
        RailWidth.Width = new(p.Compact ? 68 : 256);
        string name = route switch {
            "Game" => T("Game settings"),
            _ => T(route)
        };
        SectionTitle.Text = "  -  " + name;
        var menu = IconButton("bars",p.Compact ? T("Expand") : T("Collapse"), () => Change(() => p.Compact = !p.Compact));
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
        void Link(Panel parent,string id,string text,string icon)
        {
            bool current = route == id || (id == "Launch" && route is "Keys" or "Game" or "Welcome");
            var btn = Btn("",() => Go(id));
            btn.ToolTip = text; btn.Height = 44;
            SizeToWindow(btn);
            btn.Background = current ? B("Lift") : Brushes.Transparent;
            btn.Padding = new(0); btn.Margin = new(0,2,0,2);
            btn.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            var content = new DockPanel();
            content.Children.Add(new Border { Width=3, Height=16, CornerRadius=new(2), Background=current ? Accent : Brushes.Transparent, VerticalAlignment=VerticalAlignment.Center });
            var symbol = new Border { Child = Glyph(icon,16), Width = p.Compact ? 42 : 36 };
            content.Children.Add(symbol);
            if (!p.Compact)
            {
                var label = Txt(text,14,current ? "Ink" : "Soft",true);
                label.Margin = new(8,0,4,0);
                content.Children.Add(label);
            }
            btn.Content = content;
            System.Windows.Automation.AutomationProperties.SetName(btn,text);
            parent.Children.Add(btn);
        }
        Group(Nav,T("General"));
        Link(Nav,"Home",T("Home"),"house");
        Link(Nav,"Launch",T("Launch"),"play");
        Group(Nav,T("Library"));
        Link(Nav,"Mods",T("Mods"),"puzzle-piece");
        Link(Nav,"Saves",T("Saves"),"floppy-disk");
        Link(Nav,"Multiplayer",T("Multiplayer"),"user-group");
        Group(Nav,T("More"));
        Link(Nav,"Downloads",T("Downloads"),"download");
        Link(Nav,"Changelog",T("Changelog"),"file-lines");
        Link(Nav,"Tools",T("Tools"),"screwdriver-wrench");
        Link(Footer,"Settings",T("Settings"),"gear");
        var quit = IconButton("power-off",T("Exit"),Close); quit.Background = Brushes.Transparent;
        var github = ActionLink("GitHub  ↗", () => Open("https://github.com/samudinnye/MelonLauncher"));
        var language = Btn("◎   "+p.Language.ToUpperInvariant(),()=>Go("Settings"));
        language.Tag="pill"; language.Padding=new(12,4,12,4);
        Footer.Children.Add(new Border { Child = p.Compact ? quit : Split(Row(github,language),quit), BorderBrush=B("Edge"),
            BorderThickness=new(0,1,0,0), Padding=new(0,9,0,4), Margin=new(0,9,0,0) });
        if (route is "Keys" or "Tools" or "Downloads" or "Changelog" or "Welcome") Add(Heading(name));
    }
}
