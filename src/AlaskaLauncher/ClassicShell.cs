using System.Windows.Media.Animation;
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
    static ImageBrush Artwork(string file)
    {
        var path = file.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
            ? file : file + ".png";
        return new(new BitmapImage(new Uri("pack://application:,,,/Assets/" + path))) { Stretch = Stretch.UniformToFill };
    }

    FrameworkElement? entranceTarget;
    void AnimatePageEntrance()
    {
#if !VISUAL_CHECK
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var target = entranceTarget ?? Body;
        if (!ReferenceEquals(target, Body))
        {
            Body.BeginAnimation(OpacityProperty, null);
            Body.Opacity = 1;
            Body.RenderTransform = Transform.Identity;
        }
        var slide = new TranslateTransform(0, 14);
        target.RenderTransform = slide;
        slide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(14, 0, TimeSpan.FromMilliseconds(200)) { EasingFunction = ease });
        target.BeginAnimation(OpacityProperty, new DoubleAnimation(0.15, 1, TimeSpan.FromMilliseconds(180)) { EasingFunction = ease });
        if (PageHeader.Visibility == Visibility.Visible && PageHeader.Child is Border { Child: TextBlock title })
        {
            var headerSlide = new TranslateTransform(0, 8);
            title.RenderTransform = headerSlide;
            headerSlide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(8, 0, TimeSpan.FromMilliseconds(220)) { EasingFunction = ease });
            title.BeginAnimation(OpacityProperty, new DoubleAnimation(0.25, 1, TimeSpan.FromMilliseconds(220)) { EasingFunction = ease });
        }
#endif
    }

    void InteractiveCard(Border card, Action? onClick = null, double hoverScale = 1.016, Brush? restBrush = null)
    {
        var baseBrush = restBrush ?? card.BorderBrush ?? B("Edge");
        var scale = new ScaleTransform(1, 1);
        card.RenderTransformOrigin = new(0.5, 0.5);
        card.RenderTransform = scale;
        if (onClick != null) card.Cursor = System.Windows.Input.Cursors.Hand;
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        card.MouseEnter += (_, _) =>
        {
            card.BorderBrush = B("Hover");
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(hoverScale, TimeSpan.FromMilliseconds(140)) { EasingFunction = ease });
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(hoverScale, TimeSpan.FromMilliseconds(140)) { EasingFunction = ease });
        };
        card.MouseLeave += (_, _) =>
        {
            card.BorderBrush = baseBrush;
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(160)) { EasingFunction = ease });
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(160)) { EasingFunction = ease });
        };
        if (onClick != null)
        {
            card.MouseLeftButtonDown += (_, _) =>
            {
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.985, TimeSpan.FromMilliseconds(70)));
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.985, TimeSpan.FromMilliseconds(70)));
            };
            card.MouseLeftButtonUp += (_, e) =>
            {
                if (e.Handled) return;
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(hoverScale, TimeSpan.FromMilliseconds(100)));
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(hoverScale, TimeSpan.FromMilliseconds(100)));
                try { onClick(); } catch (Exception ex) { Error(ex); }
            };
        }
    }

    void ToggleSidebar(object sender, RoutedEventArgs args)
    {
        double from = p.Compact ? 76 : 222;
        p.Compact = !p.Compact;
        Save();
        double to = p.Compact ? 76 : 222;
        Nav.Children.Clear(); Footer.Children.Clear();
        ClassicShell(page);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var dur = TimeSpan.FromMilliseconds(200);
        Rail.BeginAnimation(WidthProperty, new DoubleAnimation(from, to, dur) { EasingFunction = ease });
        WindowBar.BeginAnimation(MarginProperty, new ThicknessAnimation(new Thickness(from, 0, 0, 0), new Thickness(to, 0, 0, 0), dur) { EasingFunction = ease });
        Pages.BeginAnimation(MarginProperty, new ThicknessAnimation(new Thickness(from, 0, 0, 0), new Thickness(to, 0, 0, 0), dur) { EasingFunction = ease });
    }

    void SetPageHeader(string route)
    {
        var vis = route == "Home" ? Visibility.Collapsed : Visibility.Visible;
        PageHeader.Visibility = vis;
        PageBackdrop.Visibility = vis;
        if (route == "Home")
        {
            PageHeader.Child = null;
            PageHeader.Background = Brushes.Transparent;
            PageBackdrop.Child = null;
            PageBackdrop.Background = null;
            return;
        }
        var title = route switch
        {
            "Launch" => "Versions", "AddMods" => "Add mods", "Game" or "Keys" => "Game settings",
            "Welcome" => "Setup", _ => route
        };
        var picture = route switch
        {
            "Launch" or "Multiplayer" => "wetlands",
            "Changelog" or "AddMods" or "Downloads" or "Settings" => "marina",
            "Game" or "Keys" or "Tools" => "Vice_City_01.jpg",
            "Saves" => "Leonida_Keys_01.jpg",
            _ => "sunset"
        };
        var label = TitleText(T(title), 40);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.Margin = new(0, 12, 0, 0);
        label.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 14, ShadowDepth = 2, Opacity = .70 };
        PageBackdrop.Background = Artwork(picture);
        var ground = ((SolidColorBrush)B("Ground")).Color;
        PageBackdrop.Child = new Border
        {
            Background = new LinearGradientBrush(new GradientStopCollection
            {
                new(ColorBrush("#42091020").Color, 0.00),
                new(ColorBrush("#5C0B111E").Color, 0.18),
                new(ColorBrush("#860D131D").Color, 0.38),
                new(Color.FromArgb(0xBA, ground.R, ground.G, ground.B), 0.58),
                new(Color.FromArgb(0xE0, ground.R, ground.G, ground.B), 0.76),
                new(Color.FromArgb(0xF6, ground.R, ground.G, ground.B), 0.90),
                new(ground, 1.00)
            }, 90)
        };
        PageHeader.Background = Brushes.Transparent;
        PageHeader.Child = new Border { Child = label, Background = Brushes.Transparent };
    }

    void ClassicShell(string route)
    {
        bool home = route == "Home";
        SetPageHeader(route);
        double width = p.Compact ? 76 : 222;
        Rail.BeginAnimation(WidthProperty, null);
        WindowBar.BeginAnimation(MarginProperty, null);
        Pages.BeginAnimation(MarginProperty, null);
        Rail.Width = width;
        Brand.Children[1].Visibility = Brand.Children[2].Visibility = p.Compact ? Visibility.Collapsed : Visibility.Visible;
        Brand.Children[0].SetValue(MarginProperty, p.Compact ? new Thickness(0) : new Thickness(0,0,9,0));
        WindowBar.Margin = new(width,0,0,0);
        Pages.Margin = new(width,0,0,0);
        WindowBar.Background = Shade("#65080A16","#00080A16");
        CollapseRail.ToolTip = T(p.Compact ? "Expand" : "Collapse");
        Viewport.Padding = home || route is "Launch" or "Changelog" or "Mods" or "AddMods" ? new(0) : new(26,12,26,22);
        SideMenu.Visibility = route == "Settings" ? Visibility.Visible : Visibility.Collapsed;

        void Link(StackPanel parent,string id,string icon,string? text=null)
        {
            var label = T(text ?? id);
            var active = route == id || (route=="AddMods" && id=="Mods") || (route=="Keys" && id=="Game");
            var button = Btn("",()=>Go(id));
            button.Style = (Style)FindResource("NavButton");
            if (p.Compact) button.ToolTip = label;
            System.Windows.Automation.AutomationProperties.SetName(button,label);
            button.Background = active ? B("Primary") : Brushes.Transparent;
            button.HorizontalContentAlignment = p.Compact ? HorizontalAlignment.Center : HorizontalAlignment.Stretch;
            button.Margin = new(0,2,0,2);
            button.Padding = new(p.Compact ? 0 : 14,0,p.Compact ? 0 : 4,0);
            button.MinHeight = 40;
            if (!active)
            {
                button.MouseEnter += (_, _) => button.Background = ColorBrush("#1E283A");
                button.MouseLeave += (_, _) => button.Background = Brushes.Transparent;
            }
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
        Link(Nav,"Launch","play","Versions");
        Link(Nav,"Mods","puzzle-piece");
        Link(Nav,"Saves","floppy-disk");
        Link(Nav,"Multiplayer","user-group");
        Divider();
        Link(Nav,"Game","gamepad","Game settings");
        Link(Nav,"Downloads","download");
        Link(Nav,"Tools","screwdriver-wrench");
        Link(Nav,"Changelog","file-lines");
        Link(Footer,"Welcome","user","Setup");
        Link(Footer,"Settings","gear");
        var version = Txt("v"+ReleaseLine.Current,11,"Mute");
        version.HorizontalAlignment = HorizontalAlignment.Center;
        Footer.Children.Add(version);
    }
}
