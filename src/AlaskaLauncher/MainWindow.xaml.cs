global using System.IO;
global using System.Windows;
global using System.Windows.Controls;
global using System.Windows.Media;
global using System.Diagnostics;
global using AlaskaLauncher.Services;
global using AlaskaLauncher.Models;
global using Microsoft.Win32;
global using System.Text.Json;
using System.Windows.Media.Imaging;
using System.Text.RegularExpressions;

namespace AlaskaLauncher;

public partial class MainWindow : Window
{
    static readonly string Root = Path.Combine(File.Exists(Path.Combine(AppContext.BaseDirectory, "portable.flag")) ?
        AppContext.BaseDirectory : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AlaskaLauncher");
    static readonly string Config = Path.Combine(Root, "config", "launcher.json");
    readonly Preferences p = Preferences.Load(Config);
    string Runner => p.Folder != "" ? p.Folder : p.RunnerKey == "" ?
        Path.Combine(Root, "runners", "LarpCity") : ManagedRunners.Folder(Root, p.RunnerKey);
    string Exe => Path.Combine(Runner, "bin", "larp.exe");
    string Data => Path.Combine(Runner, "data", "7952987A");
    string Saves => Path.Combine(Data, "saves");
    bool Installed => File.Exists(Exe);
    string VersionTag => RunnerTag(Runner);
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
        if (p.RunnerKey != "") platformFilter = p.RunnerKey;
        // Publish the launcher activity as soon as the process starts, before any navigation.
        SyncDiscord();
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
        Loaded += (_, _) => Go("Home");
        ContentRendered += OnFirstRender;
    }
    void Minimize(object s, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    void Maximize(object s, RoutedEventArgs e) => WindowState = WindowState == WindowState.Normal ? WindowState.Maximized : WindowState.Normal;
    void Quit(object s, RoutedEventArgs e) => Close();
    void Account(object s, RoutedEventArgs e) => Go("Settings");
    void Notice(string msg) { StatusBar.Visibility = Visibility.Visible; Status.Text = msg; Status.ToolTip = msg; }
    void Error(Exception ex)
    {
        TestFailure(ex);
        Notice(ex is MissingModFileException ? T("Missing mod file") : ex.Message);
        try { Directory.CreateDirectory(Root); File.AppendAllText(Path.Combine(Root, "launcher.log"), DateTime.Now + " " + ex + "\n"); } catch (IOException) { }
        ErrorWindow(ex).ShowDialog();
    }
    bool Ask(string text) => MessageBox.Show(this, text, "AlaskaLauncher", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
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
        b.Background = B("Lift"); b.Foreground = B("Ink");
        b.Padding = new(14,7,14,7); b.FontSize = 13;
        if (primary) { b.Background = B("Primary"); b.Foreground = Brushes.White; }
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
        CornerRadius = new(10),
        BorderBrush = B("Edge"),
        BorderThickness = new(1),
        Padding = new(18),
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
    void Go(string to)
    {
        try
        {
            if (!busy && page != to) StatusBar.Visibility = Visibility.Collapsed;
            homeUpdate = updateControls = null;
            page = to;
            SyncDiscord();
            Nav.Children.Clear(); Footer.Children.Clear(); Body.Children.Clear(); Viewport.ScrollToTop();
            Shell.LayoutTransform = new ScaleTransform(p.Scale, p.Scale);
            SideMenu.Children.Clear();
            ClassicShell(to);
            switch (to)
            {
                case "Home": QuickPlay(); break;
                case "Launch": LaunchPage(); break;
                case "Settings": ClassicSettings(); break;
                case "Game": SettingsPage(); break;
                case "Keys": Keys(); break;
                case "Mods": Mods(); break;
                case "Saves": SavesList(); break;
                case "Tools": Tools(); break;
                case "Downloads": Downloads(); break;
                case "Multiplayer": Add(Hero(T("MULTIPLAYER"), T("Coming soon"))); break;
                case "Changelog":
                    Add(Card(Label(ReleaseLine.Current + "   /   Windows x64"), Txt(T("Setup installs AlaskaLauncher in Program Files."), 19, "Ink", true)),
                    Card(Label("0.1.11   /   Windows x64"), Txt(T("Setup checks write access before installing."), 19, "Ink", true)),
                    Card(Label("0.1.10   /   Windows x64"), Txt(T("Manage separate LarpCity builds and use one game path."), 19, "Ink", true)),
                    Card(Label("0.1.9   /   Windows x64"), Txt(T("Collapsible sidebar and dedicated setup folder."), 19, "Ink", true)),
                    Card(Label("0.1.8   /   Windows x64"), Txt(T("New home, animated startup logo and setup wizard."), 19, "Ink", true)),
                    Card(Label("0.1.7   /   Windows x64"), Txt(T("Launcher update checks, new banners and a compact startup logo."), 19, "Ink", true)),
                    Card(Label("0.1.6   /   Windows x64"), Txt(T("Game window title and missing mod alerts."), 19, "Ink", true)),
                    Card(Label("0.1.5   /   Windows x64"), Txt(T("Blue Classic layout, mod cards and all save slots."), 19, "Ink", true)),
                    Card(Label("0.1.4   /   Windows x64"), Txt(T("Built-in Discord integration and a single Windows package."), 19, "Ink", true)),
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
        var art = new ImageBrush(new BitmapImage(new Uri("pack://application:,,,/Assets/wetlands.png"))) { Stretch = Stretch.UniformToFill };
        var name = Txt(title, 46, "Ink", true); name.FontFamily = Face;
        var text = Stack(Label("A L A S K A    /    W I N D O W S    X 6 4"), name, Txt(caption, 16));
        Grid composition = new();
        composition.Children.Add(text);
        text.VerticalAlignment = VerticalAlignment.Bottom; text.Margin = new(34);
        return new Border
        {
            Background = art,
            Height = 248,
            CornerRadius = new(18),
            Margin = new(0, 0, 0, 16),
            Child = new Border { CornerRadius = new(18), Background = new LinearGradientBrush(Color.FromArgb(230, 9, 6, 16), Color.FromArgb(15, 9, 13, 10), 0), Child = composition }
        };
    }
}
