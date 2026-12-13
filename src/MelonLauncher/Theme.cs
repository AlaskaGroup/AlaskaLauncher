using System.Windows.Media.Imaging;
using System.Windows.Controls.Primitives;

namespace MelonLauncher;

public partial class MainWindow
{
    sealed class NavHeight : System.Windows.Data.IValueConverter
    {
        public object Convert(object value, Type type, object parameter, System.Globalization.CultureInfo culture)
            => Math.Clamp(Math.Floor(((double)value - 245) / 10) - 10, 34, 48);
        public object ConvertBack(object value, Type type, object parameter, System.Globalization.CultureInfo culture)
            => throw new NotSupportedException();
    }

    Brush Accent => p.Classic ? B("Mint") : Pink;
    static readonly Brush Pink = new SolidColorBrush(Color.FromRgb(255, 37, 105));
    static readonly Brush Wine = new SolidColorBrush(Color.FromRgb(51, 13, 31));
    static readonly Brush Tile = new SolidColorBrush(Color.FromRgb(23, 19, 28));
    FontFamily Face => (FontFamily)FindResource("DisplayFace");
    TextBlock TitleText(string name, double size)
    {
        var t = Txt(name.ToUpperInvariant(), size, "Ink", true);
        t.FontFamily = Face; t.Margin = new(0);
        return t;
    }
    Button Pill(string name, Action action, bool active)
    {
        var btn = Btn(name, action);
        btn.Background = B(active ? "Ink" : "Lift");
        btn.Foreground = B(active ? "Ground" : "Soft");
        btn.Padding = new(14, 3, 14, 3);
        btn.FontWeight = FontWeights.Bold; btn.Tag = "pill";
        return btn;
    }
    Button ActionLink(string name, Action action)
    {
        var btn = Btn(name, action);
        btn.Background = Brushes.Transparent; btn.Foreground = B("Mint");
        btn.Padding = new(4); btn.FontWeight = FontWeights.Bold;
        return btn;
    }
    static readonly BitmapImage scenes = new(new Uri("pack://application:,,,/Assets/scenes.jpg"));
    static Brush Scene(int index)
    {
        int w = scenes.PixelWidth / 3, h = scenes.PixelHeight / 4;
        var crop = new CroppedBitmap(scenes, new Int32Rect(index % 3 * w + 6, index % 12 / 3 * h + 6, w - 12, h - 12));
        return new ImageBrush(crop) { Stretch = Stretch.UniformToFill };
    }
    static Border Banner(int index, int height, UIElement content)
    {
        var radius = new CornerRadius(14, 14, 0, 0);
        return new Border { CornerRadius = radius, Background = Scene(index), Height = height,
            Child = new Border { CornerRadius = radius, Padding = new(10,4,10,7), Child = content,
                Background = new LinearGradientBrush(Color.FromArgb(65,7,5,12),Color.FromArgb(195,8,5,14),90) } };
    }
    static DockPanel Split(UIElement left, UIElement right)
    {
        DockPanel panel = new();
        DockPanel.SetDock(right, Dock.Right);
        panel.Children.Add(right); panel.Children.Add(left); return panel;
    }
    TextBox SearchBox(double width)
    {
        var box = new TextBox { Width = width, Padding = new(9,7,9,7), Margin = new(0), ToolTip = T("Search") };
        return box;
    }
    Button ChoiceButton(string current, IEnumerable<(string value,string text)> choices, Action<string> save)
    {
        var btn = Btn("", () => { });
        btn.Width = 224; btn.Padding = new(12,8,12,8); btn.Margin = new(0,4,0,4);
        btn.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        var label = Txt(current, 14, "Ink", true); label.Margin = new(0); label.TextWrapping = TextWrapping.NoWrap; label.TextTrimming = TextTrimming.CharacterEllipsis;
        btn.Content = Split(label, new TextBlock { Text = "⌄", Foreground = B("Soft") });
        var options = Stack();
        var popup = new Popup { PlacementTarget = btn, Placement = PlacementMode.Bottom, StaysOpen = false, AllowsTransparency = true,
            Child = new Border { Background = B("Card"), BorderBrush = B("Edge"), BorderThickness = new(1), Padding = new(4), CornerRadius = new(10),
                Child = new ScrollViewer { Width = 214, MaxHeight = 290, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = options } } };
        btn.Click += (_, _) =>
        {
            if (options.Children.Count == 0)
                foreach (var (value, text) in choices)
                {
                    var item = Btn(text, () => { popup.IsOpen = false; save(value); });
                    item.Margin = new(0); item.Padding = new(10,6,10,6); item.HorizontalContentAlignment = HorizontalAlignment.Left;
                    item.Background = text == current ? B("Lift") : Brushes.Transparent;
                    options.Children.Add(item);
                }
            popup.IsOpen = true;
        };
        return btn;
    }
    FrameworkElement WithHint(TextBox box)
    {
        var hint = Txt(T("Search"), 14, "Soft"); hint.Margin = new(12,0,0,0); hint.IsHitTestVisible = false;
        void Sync() => hint.Visibility = box.Text.Length > 0 ? Visibility.Collapsed : Visibility.Visible;
        box.TextChanged += (_,_) => Sync(); Sync();
        var grid = new Grid { Margin = new(0,0,0,8), VerticalAlignment = VerticalAlignment.Center };
        grid.Children.Add(box); grid.Children.Add(hint); return grid;
    }
}
