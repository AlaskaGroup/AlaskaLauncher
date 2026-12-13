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
    readonly LanguageCatalog words = new();
    string T(string key) => words.Translate(p.Language, key);
    void Save() => Preferences.Write(Config, p);
    partial void InstallFixture();
    partial void TestFailure(Exception error);
    public MainWindow()
    {
        InitializeComponent();
        InstallFixture();
        Width = Math.Clamp(p.Width, MinWidth, Math.Max(MinWidth, SystemParameters.WorkArea.Width));
        Height = Math.Clamp(p.Height, MinHeight, Math.Max(MinHeight, SystemParameters.WorkArea.Height));
        if (p.Maximized) WindowState = WindowState.Maximized;
        Closing += (_, e) =>
        {
            if (busy || playing) { e.Cancel = true; Notice(T("Finish the operation or game first.")); return; }
            if (WindowState == WindowState.Normal) { p.Width = Width; p.Height = Height; }
            try { Save(); } catch (Exception ex) { Notice(ex.Message); }
        };
        Closed += (_, _) => discord.Dispose();
        Loaded += (_, _) => Go(p.Classic || p.Ready ? "Home" : "Welcome");
    }
    void Minimize(object s, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    void Maximize(object s, RoutedEventArgs e) => WindowState = WindowState == WindowState.Normal ? WindowState.Maximized : WindowState.Normal;
    void Quit(object s, RoutedEventArgs e) => Close();
    void Account(object s, RoutedEventArgs e) => Go("Settings");
    void Notice(string msg) { StatusBar.Visibility = Visibility.Visible; Status.Text = msg; Status.ToolTip = msg; }
    void Error(Exception ex)
    {
        TestFailure(ex);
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
        if (p.Classic)
        {
            b.Background = B("Lift"); b.Foreground = B("Ink");
            b.Padding = new(14,7,14,7); b.FontSize = 13;
        }
        if (primary) { b.Background = Accent; if (p.Classic) b.Foreground = Brushes.Black; }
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
        CornerRadius = new(p.Classic ? 12 : 14),
        BorderBrush = B("Edge"),
        BorderThickness = new(p.Classic ? 0 : 1),
        Padding = new(p.Classic ? 18 : 19),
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
        if (playing || Process.GetProcessesByName("larp").Length > 0) throw new IOException(T("Close LarpCity first."));
    }
    void Edit() { Idle(); if (busy) throw new IOException(T("Operation in progress.")); }
    void RequireRunner() { if (!Installed) throw new IOException(T("Install or locate LarpCity first.")); }
    readonly (string en, string icon)[] links = [
        ("Home","\uE80F"),("Versions","\uECA5"),("Mods","\uE74C"),("Saves","\uE74E"),
        ("Multiplayer","\uE716"),("Downloads","\uE896"),("Changelog","\uE81C"),
        ("Tools","\uE90F")];
    void Go(string to)
    {
        try
        {
            if (!busy && page != to) StatusBar.Visibility = Visibility.Collapsed;
            page = to;
            SyncDiscord();
            Nav.Children.Clear(); Footer.Children.Clear(); Body.Children.Clear(); Viewport.ScrollToTop();
            Shell.LayoutTransform = new ScaleTransform(p.Scale, p.Scale);
            LayoutMode();
            if (p.Classic)
            {
                ClassicShell(to);
            }
            else
            {
                RailWidth.Width = new(p.Compact ? 72 : p.Classic ? 256 : 232);
                Brand.Visibility = p.Compact ? Visibility.Collapsed : Visibility.Visible;
                Profile.Content = "◎   " + p.Language.ToUpperInvariant();
                Profile.ToolTip = p.Name + "   /   " + T("Settings");
                Tabs.Children.Clear();
                bool gamePage = to is "Home" or "Game" or "Keys" or "Mods" or "Saves" or "Tools";
                void Link(Panel parent, string title, string glyph, Action action, bool active = false)
                {
                    var btn = Btn("", action);
                    btn.Tag = "tile"; btn.Margin = new(0, 5, 0, 5); btn.Padding = new(0); btn.ToolTip = title;
                    btn.Height = p.Classic ? 39 : 48;
                    if (!p.Classic && parent == Nav)
                    {
                        btn.SetBinding(HeightProperty, new System.Windows.Data.Binding("ActualHeight")
                        {
                            Source = Shell, Converter = new NavHeight()
                        });
                    }
                    if (p.Compact) btn.Width = 48;
                    btn.HorizontalContentAlignment = p.Compact ? HorizontalAlignment.Center : HorizontalAlignment.Left;
                    btn.Background = active ? Wine : p.Compact ? Tile : Brushes.Transparent;
                    var icon = Txt(glyph, 21, glyph == "\uE710" ? "Mint" : "Ink");
                    icon.FontFamily = new("Segoe MDL2 Assets"); icon.Margin = new(p.Compact ? 0 : 12, 0, p.Compact ? 0 : 12, 0);
                    var content = new StackPanel { Orientation = Orientation.Horizontal };
                    content.Children.Add(icon);
                    if (!p.Compact) content.Children.Add(Txt(title, 14, active ? "Mint" : "Ink", true));
                    btn.Content = content; parent.Children.Add(btn);
                }
                foreach (var l in links)
                    Link(Nav, T(l.en), l.icon, () => Go(l.en), to == l.en || (l.en == "Home" && to is "Game" or "Keys"));
                if (!p.Compact) Nav.Children.Add(Label(T("Pinned")));
                else Nav.Children.Add(new Border { Background = B("Edge"), Height = 1, Margin = new(9,8,9,8) });
                if (Installed && p.Pin)
                {
                    Link(Nav, "LarpCity  " + (playing ? "●" : VersionTag), "\uE768", () => Go("Home"));
                    if (p.Compact) ((Button)Nav.Children[^1]).Background = Scene(0);
                }
                Link(Nav, T("Add version"), "\uE710", () => Go("Versions"));
                Link(Footer, p.Compact ? T("Expand") : T("Collapse"), p.Compact ? "\uE76C" : "\uE76B", () => Change(() => p.Compact = !p.Compact));
                Link(Footer, T("Settings"), "\uE713", () => Go("Settings"), to == "Settings");
                if (!p.Compact) Footer.Children.Add(Txt("   MelonLauncher    /    v" + ReleaseLine.Current, 12, "Mute"));
                if (gamePage)
                {
                    foreach (var (id, name) in new[] { ("Home", T("Play")), ("Game", T("Settings")), ("Mods", T("Mods")), ("Saves", T("Saves")), ("Keys", T("Keys")), ("Tools", T("Stats")) })
                    {
                        var tab = Pill(name.ToUpperInvariant(), () => Go(id), false);
                        tab.Foreground = B(id == to ? "Ink" : "Soft");
                        tab.Background = id == to ? B("Lift") : Brushes.Transparent;
                        tab.FontFamily = Face; tab.FontSize = 20; tab.FontWeight = FontWeights.Bold;
                        tab.Padding = new(13, 5, 13, 5); tab.Margin = new(0);
                        Tabs.Children.Add(tab);
                    }
                }
                else Tabs.Children.Add(TitleText(T(to), 34));
            }
            switch (to)
            {
                case "Home": if (p.Classic) QuickPlay(); else Home(); break;
                case "Launch": LaunchPage(); break;
                case "Backup": BackupPage(); break;
                case "Folders": FoldersPage(); break;
                case "Catalog": Mods(); break;
                case "Settings" when p.Classic: ClassicSettings(); break;
                case "Versions": Versions(); break;
                case "Game": SettingsPage(); break;
                case "Keys": Keys(); break;
                case "Mods": if (p.Classic) ModList(); else Mods(); break;
                case "Saves": if (p.Classic) SavesList(); else SavePage(); break;
                case "Tools": Tools(); break;
                case "Downloads": Downloads(); break;
                case "Multiplayer": Add(Hero(T("MULTIPLAYER"), T("Coming soon"))); break;
                case "Changelog":
                    Add(Card(Label(ReleaseLine.Current + "   /   Windows x64"), Txt(T("Built-in Discord integration and a single Windows package."), 19, "Ink", true)),
                    Card(Label("0.1.3   /   Windows x64"), Txt(T("Discord activity for launcher and game sessions."), 19, "Ink", true)),
                    Card(Label("0.1.2   /   Windows x64"), Txt(T("Classic layout with Quick Play, folder management and a new settings page."), 19, "Ink", true)),
                    Card(Label("0.1.1   /   Windows x64"), Txt(T("New layout, formatted release notes and three languages."), 19, "Ink", true)), Card(Label("0.1.0   /   Windows x64"), Txt(T("First development build"), 26, "Ink", true),
                    Txt(T("LarpCity library, game settings, controls, local mods and rotating save backups.")))); break;
                default: AccountPage(); break;
            }
        }
        catch (Exception ex) { Error(ex); }
    }
    Border Hero(string title, string caption, params UIElement[] buttons)
    {
        var art = new ImageBrush(new BitmapImage(new Uri("pack://application:,,,/Assets/coast.jpg"))) { Stretch = Stretch.UniformToFill };
        var name = Txt(title, p.Classic ? 46 : 98, "Ink", true); name.FontFamily = Face;
        var text = Stack(Label("M E L O N    /    W I N D O W S    X 6 4"), name, Txt(caption, 16));
        Grid composition = new();
        composition.Children.Add(text);
        if (buttons.Length > 0 && !p.Classic)
        {
            var current = VersionTag;
            var latest = releases.FirstOrDefault(r => !r.prerelease && r.assets.Any(a => a.Platform != null && (!Installed || LarpCityBuild.CanUpdate(Runner, a.Platform))));
            var versions = Btn(latest == null ? T("Browse versions   ›") : T("Stable   ") + latest.tag_name + "   ›", () => Go("Versions"));
            var options = Btn(T("Launch options   ›"), () => Go("Settings"));
            var controls = Stack(Label("L A R P C I T Y    /    " + current), versions, Row(buttons), options);
            composition.Children.Add(new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(226, 15, 10, 21)),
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
            Height = p.Classic ? 248 : 458,
            CornerRadius = new(18),
            Margin = new(0, 0, 0, 16),
            Child = new Border { CornerRadius = new(18), Background = new LinearGradientBrush(Color.FromArgb(230, 9, 6, 16), Color.FromArgb(15, 9, 13, 10), 0), Child = composition }
        };
    }
}
