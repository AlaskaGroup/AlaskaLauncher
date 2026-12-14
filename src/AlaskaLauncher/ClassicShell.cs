using System.Windows.Media.Imaging;

namespace AlaskaLauncher;

public partial class MainWindow
{
    static SolidColorBrush ColorBrush(string hex) => new((Color)ColorConverter.ConvertFromString(hex));
    static Brush Shade(string from, string to, double angle = 90) => new LinearGradientBrush(ColorBrush(from).Color, ColorBrush(to).Color, angle);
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
    static ImageBrush Artwork(string file) => new(new BitmapImage(new Uri("pack://application:,,,/Assets/"+file+".png")))
        { Stretch = Stretch.UniformToFill };

    void ToggleSidebar(object sender, RoutedEventArgs args) => Change(()=>p.Compact=!p.Compact);

    void ClassicShell(string route)
    {
        bool home = route == "Home";
        Backdrop.Background = Artwork("sunset");
        Tint.Background = home ? Shade("#AA050818","#00070A13",0) : ColorBrush("#C610141B");
        Vignette.Background = new LinearGradientBrush(new GradientStopCollection {
            new(ColorBrush(home ? "#A3070814" : "#AD10141B").Color,0),
            new(ColorBrush(home ? "#00070814" : "#FF10141B").Color,home ? .29 : .32),
            new(ColorBrush(home ? "#FC090B14" : "#FF10141B").Color,1)
        },90);
        double width = p.Compact ? 76 : 222;
        Rail.Width = width;
        Brand.Children[1].Visibility = Brand.Children[2].Visibility = p.Compact ? Visibility.Collapsed : Visibility.Visible;
        Brand.Children[0].SetValue(MarginProperty, p.Compact ? new Thickness(0) : new Thickness(0,0,9,0));
        WindowBar.Margin = new(width,0,0,0);
        Pages.Margin = new(width,48,0,0);
        CollapseRail.ToolTip = T(p.Compact ? "Expand" : "Collapse");
        Viewport.Padding = home ? new(38,0,38,0) : new(24,12,24,28);
        SideMenu.Visibility = route is "Settings" or "Changelog" ? Visibility.Visible : Visibility.Collapsed;

        void Link(StackPanel parent,string id,string icon,string? text=null)
        {
            var label = T(text ?? id);
            var active = route == id;
            var button = Btn("",()=>Go(id));
            button.ToolTip = label;
            System.Windows.Automation.AutomationProperties.SetName(button,label);
            button.Background = active ? B("Primary") : Brushes.Transparent;
            button.HorizontalContentAlignment = p.Compact ? HorizontalAlignment.Center : HorizontalAlignment.Stretch;
            button.Margin = new(0,2,0,2);
            button.Padding = new(p.Compact ? 0 : 14,0,p.Compact ? 0 : 4,0);
            button.MinHeight = 40;
            var line = new DockPanel();
            var glyph = Glyph(icon,16);
            if (active) ((System.Windows.Shapes.Path)glyph.Child).Fill=Brushes.White;
            line.Children.Add(glyph);
            if (!p.Compact)
            {
                var name=Txt(label,14,active ? "Ink" : "Soft",active);
                name.Margin=new(14,4,0,4);
                line.Children.Add(name);
            }
            button.Content=line;
            parent.Children.Add(button);
        }
        void Divider() => Nav.Children.Add(new Border { Background=B("Edge"),Height=1,Margin=new(12,10,12,10) });
        Link(Nav,"Home","house");
        Link(Nav,"Launch","play","Emulators");
        Link(Nav,"Mods","puzzle-piece");
        Link(Nav,"Saves","floppy-disk");
        Link(Nav,"Multiplayer","user-group");
        Divider();
        Link(Nav,"Game","gamepad","Game settings");
        Link(Nav,"Keys","keyboard","Controls");
        Link(Nav,"Downloads","download");
        Link(Nav,"Tools","screwdriver-wrench");
        Link(Nav,"Changelog","file-lines");
        Link(Footer,"Welcome","user","Setup");
        Link(Footer,"Settings","gear");
        var version = Txt("v"+ReleaseLine.Current,11,"Mute");
        version.HorizontalAlignment = HorizontalAlignment.Center;
        Footer.Children.Add(version);
        if (route is "Keys" or "Tools" or "Downloads" or "Changelog" or "Welcome") Add(Heading(T(route)));
        if (route=="Changelog") SideMenu.Children.Add(Btn("‹   "+T("Settings"),()=>Go("Settings")));
    }
}
