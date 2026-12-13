global using System.IO;
global using System.Windows;
global using System.Windows.Controls;
global using System.Windows.Media;
global using System.Diagnostics;
global using MelonLauncher.Services;
global using MelonLauncher.Models;
global using Microsoft.Win32;
global using System.Text.Json;
using System.Windows.Media.Imaging;
using System.Text.RegularExpressions;

namespace MelonLauncher;

public partial class MainWindow : Window
{
    static readonly string Root = Path.Combine(File.Exists(Path.Combine(AppContext.BaseDirectory, "portable.flag")) ?
        AppContext.BaseDirectory : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MelonLauncher");
    static readonly string Config = Path.Combine(Root, "config", "launcher.json");
    readonly Preferences p = Preferences.Load(Config);
    string Runner => p.Folder == "" ? Path.Combine(Root, "runners", "LarpCity") : p.Folder;
    string Exe => Path.Combine(Runner, "bin", "larp.exe");
    string Data => Path.Combine(Runner, "data", "7952987A");
    string Saves => Path.Combine(Data, "saves");
    bool Installed => File.Exists(Exe);
    string VersionTag => File.Exists(Path.Combine(Runner, ".melon-version")) ? File.ReadAllText(Path.Combine(Runner, ".melon-version")).Trim() : "";
    string Build => VersionTag + " / " + LarpCityBuild.InstalledPlatform(Runner);
    string page = "Home";
    bool playing, busy;
    string T(string en, string hu) => p.Hungarian ? hu : en;
    void Save() => Preferences.Write(Config, p);
    public MainWindow()
    {
        InitializeComponent();
        Width = Math.Clamp(p.Width, MinWidth, Math.Max(MinWidth, SystemParameters.WorkArea.Width));
        Height = Math.Clamp(p.Height, MinHeight, Math.Max(MinHeight, SystemParameters.WorkArea.Height));
        Closing += (_, e) =>
        {
            if (busy || playing) { e.Cancel = true; Notice(T("Finish the operation or game first.", "Előbb fejezd be a műveletet vagy a játékot.")); return; }
            if (WindowState == WindowState.Normal) { p.Width = Width; p.Height = Height; }
            try { Save(); } catch (Exception ex) { Notice(ex.Message); }
        };
        Loaded += (_, _) => Go(p.Ready ? "Home" : "Welcome");
    }
    void Minimize(object s, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    void Maximize(object s, RoutedEventArgs e) => WindowState = WindowState == WindowState.Normal ? WindowState.Maximized : WindowState.Normal;
    void Quit(object s, RoutedEventArgs e) => Close();
    void Account(object s, RoutedEventArgs e) => Go("Settings");
    void Notice(string msg) { Status.Text = msg; Status.ToolTip = msg; }
    void Error(Exception ex)
    {
        Notice(ex.Message);
        try { Directory.CreateDirectory(Root); File.AppendAllText(Path.Combine(Root, "launcher.log"), DateTime.Now + " " + ex + "\n"); } catch (IOException) { }
        MessageBox.Show(this, ex.Message, "MelonLauncher", MessageBoxButton.OK, MessageBoxImage.Warning);
    }
    bool Ask(string text) => MessageBox.Show(this, text, "MelonLauncher", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
    Brush B(string key) => (Brush)FindResource(key);
    TextBlock Txt(string text, double size = 14, string color = "Ink", bool bold = false) => new()
    {
        Text = text,
        FontSize = size,
        Foreground = B(color),
        FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
        TextWrapping = TextWrapping.Wrap,
        Margin = new(0, 4, 6, 4),
        VerticalAlignment = VerticalAlignment.Center
    };
    Button Btn(string text, Action action, bool primary = false)
    {
        Button b = new() { Content = text, HorizontalContentAlignment = HorizontalAlignment.Center };
        if (primary) { b.Background = B("Mint"); b.Foreground = B("Ground"); }
        b.Click += (_, _) => { try { action(); } catch (Exception ex) { Error(ex); } };
        return b;
    }
    static WrapPanel Row(params UIElement[] items)
    {
        WrapPanel row = new();
        foreach (var i in items) row.Children.Add(i);
        return row;
    }
    static StackPanel Stack(params UIElement[] items)
    {
        StackPanel stack = new();
        foreach (var i in items) stack.Children.Add(i);
        return stack;
    }
    void Add(params UIElement[] items) { foreach (var i in items) Body.Children.Add(i); }
    Border Card(params UIElement[] items) => new()
    {
        Background = B("Panel"),
        CornerRadius = new(14),
        BorderBrush = B("Edge"),
        BorderThickness = new(1),
        Padding = new(p.Classic ? 12 : 19),
        Margin = new(0, 6, 0, 6),
        Child = Stack(items)
    };
    TextBlock Label(string text) => Txt(text.ToUpperInvariant(), 12, "Mint", true);
    static void Open(string path) => Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    static string? Pick(string filter)
    {
        OpenFileDialog dialog = new() { Filter = filter };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
    static string? Folder()
    {
        OpenFolderDialog dialog = new();
        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }
    void Change(Action change) { change(); Save(); Go(page); }
    void Idle()
    {
        if (playing || Process.GetProcessesByName("larp").Length > 0) throw new IOException(T("Close LarpCity first.", "Előbb zárd be a LarpCityt."));
    }
    void Edit() { Idle(); if (busy) throw new IOException(T("Operation in progress.", "Művelet folyamatban.")); }
    void RequireRunner() { if (!Installed) throw new IOException(T("Install or locate LarpCity first.", "Telepítsd vagy keresd meg a LarpCityt.")); }
    readonly (string en, string hu, string icon)[] links = [
        ("Home","Kezdőlap","\uE80F"),("Versions","Verziók","\uECA5"),("Mods","Modok","\uE74C"),("Saves","Mentések","\uE74E"),
        ("Multiplayer","Többjátékos","\uE716"),("Downloads","Letöltések","\uE896"),("Changelog","Változások","\uE81C"),
        ("Tools","Eszközök","\uE90F"),("Settings","Beállítások","\uE713")];
    void Go(string to)
    {
        try
        {
            page = to;
            Nav.Children.Clear(); Footer.Children.Clear(); Body.Children.Clear(); Viewport.ScrollToTop();
            Shell.LayoutTransform = new ScaleTransform(p.Scale, p.Scale);
            RailWidth.Width = new(p.Compact ? 72 : p.Classic ? 256 : 232);
            Brand.Visibility = p.Compact ? Visibility.Collapsed : Visibility.Visible;
            Profile.Content = "●    " + p.Name + "     ·     " + (p.Hungarian ? "HU" : "EN");
            Heading.Text = to == "Welcome" ? T("Welcome", "Üdvözlünk") : to;
            void Link(Panel parent, string title, string glyph, Action action, bool active = false)
            {
                var btn = Btn("", action);
                btn.Margin = new(0, 2, 0, 2); btn.Padding = new(12, p.Classic ? 6 : 9, 12, p.Classic ? 6 : 9); btn.ToolTip = title;
                btn.HorizontalContentAlignment = HorizontalAlignment.Left;
                btn.Background = active ? B("Lift") : Brushes.Transparent;
                var icon = Txt(glyph, 18, active ? "Mint" : "Soft"); icon.FontFamily = new("Segoe MDL2 Assets"); icon.Width = 23;
                var content = new StackPanel { Orientation = Orientation.Horizontal }; content.Children.Add(icon);
                if (!p.Compact) content.Children.Add(Txt(title, 14, active ? "Mint" : "Ink", true));
                btn.Content = content; parent.Children.Add(btn);
            }
            foreach (var l in links)
            {
                if (to == l.en) Heading.Text = T(l.en, l.hu);
                Link(l.en == "Settings" ? Footer : Nav, T(l.en, l.hu), l.icon, () => Go(l.en), to == l.en);
            }
            if (!p.Compact) { var pin = Label(T("Pinned", "Rögzítve")); pin.Margin = new(12, 26, 0, 8); Nav.Children.Add(pin); }
            if (Installed && p.Pin) Link(Nav, "LarpCity  " + (playing ? "●" : VersionTag), "\uE768", () => Go("Home"));
            Link(Nav, T("Add version", "Verzió hozzáadása"), "\uE710", () => Go("Versions"));
            Link(Footer, p.Compact ? T("Expand", "Kibontás") : T("Collapse", "Összecsukás"), p.Compact ? "\uE76C" : "\uE76B", () => Change(() => p.Compact = !p.Compact));
            if (!p.Compact) Footer.Children.Add(Txt("   MelonLauncher    /    v0.1.0", 12, "Mute"));
            if (!p.Ready && to != "Welcome") Add(Btn(T("Finish setup", "Beállítás befejezése"), () => Go("Welcome")));
            if (to is "Home" or "Game" or "Keys" or "Mods" or "Saves")
            {
                WrapPanel tabs = new() { Margin = new(0, 0, 0, 12) };
                foreach (var (id, name) in new[] { ("Home", T("Play", "Játék")), ("Game", T("Game settings", "Játékbeállítások")), ("Mods", T("Mods", "Modok")), ("Saves", T("Saves", "Mentések")), ("Keys", T("Controls", "Irányítás")), ("Tools",T("Stats","Statisztika")) })
                    tabs.Children.Add(Btn(name, () => Go(id), to == id));
                Add(tabs);
                if (to is "Game" or "Keys") Heading.Text = to == "Game" ? T("Game settings", "Játékbeállítások") : T("Controls", "Irányítás");
            }
            switch (to)
            {
                case "Home": Home(); break;
                case "Versions": Versions(); break;
                case "Game": SettingsPage(); break;
                case "Keys": Keys(); break;
                case "Mods": Mods(); break;
                case "Saves": SavePage(); break;
                case "Tools": Tools(); break;
                case "Downloads": Downloads(); break;
                case "Multiplayer": Add(Hero(T("MULTIPLAYER", "TÖBBJÁTÉKOS"), T("Coming soon", "Hamarosan"))); break;
                case "Changelog":
                    Add(Card(Label("0.1.0   /   Windows x64"), Txt(T("First development build", "Első fejlesztői verzió"), 26, "Ink", true),
                    Txt(T("LarpCity library, game settings, controls, local mods and rotating save backups.", "LarpCity könyvtár, játékbeállítások, irányítás, helyi modok és mentési előzmények.")))); break;
                default: AccountPage(); break;
            }
        }
        catch (Exception ex) { Error(ex); }
    }
    Border Hero(string title, string caption, params UIElement[] buttons)
    {
        var art = new ImageBrush(new BitmapImage(new Uri("pack://application:,,,/Assets/coast.jpg"))) { Stretch = Stretch.UniformToFill };
        var name = Txt(title, p.Classic ? 46 : 68, "Ink", true); name.FontFamily = new("Bahnschrift Condensed, Segoe UI");
        var text = Stack(Label("M E L O N    /    W I N D O W S    X 6 4"), name, Txt(caption, 16));
        Grid composition = new();
        composition.Children.Add(text);
        if (buttons.Length > 0 && !p.Classic)
        {
            var current = VersionTag;
            var latest = releases.FirstOrDefault(r => !r.prerelease && r.assets.Any(a => a.Platform != null && (!Installed || LarpCityBuild.CanUpdate(Runner, a.Platform))));
            var versions = Btn(latest == null ? T("Browse versions   ›", "Verziók   ›") : T("Stable   ", "Stabil   ") + latest.tag_name + "   ›", () => Go("Versions"));
            var options = Btn(T("Launch options   ›", "Indítási beállítások   ›"), () => Go("Settings"));
            var controls = Stack(Label("L A R P C I T Y    /    " + current), versions, Row(buttons), options);
            composition.Children.Add(new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(229, 13, 16, 14)),
                CornerRadius = new(16),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new(22),
                Padding = new(20),
                Child = controls
            });
        }
        else text.Children.Add(Row(buttons));
        text.VerticalAlignment = VerticalAlignment.Bottom; text.Margin = new(34);
        return new Border
        {
            Background = art,
            Height = p.Classic ? 248 : 385,
            CornerRadius = new(18),
            Margin = new(0, 0, 0, 16),
            Child = new Border { CornerRadius = new(18), Background = new LinearGradientBrush(Color.FromArgb(230, 6, 13, 9), Color.FromArgb(15, 9, 13, 10), 0), Child = composition }
        };
    }
}
