global using System.IO;
global using System.Windows;
global using System.Windows.Controls;
global using System.Windows.Media;
global using System.Diagnostics;
global using AlaskaLauncher.Services;
global using AlaskaLauncher.Models;
global using Microsoft.Win32;
global using System.Text.Json;

using System.Text.RegularExpressions;

namespace AlaskaLauncher;

public partial class MainWindow : Window
{
    static readonly string Root = Path.Combine(File.Exists(Path.Combine(AppContext.BaseDirectory, "portable.flag")) ?
        AppContext.BaseDirectory : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AlaskaLauncher");
    internal static readonly string Config = Path.Combine(Root, "config", "launcher.json");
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
        selectedPort = PortKeys.Contains(p.SelectedPort) ? p.SelectedPort : ActivePort;
        // Keep the remembered shared selection as the active launch port too. This
        // also migrates configs saved before the shared selector changed the port.
        if (PortKeys.Contains(p.SelectedPort) &&
            (p.Port != selectedPort || p.UseVodka != (selectedPort == "Vodka")))
        {
            p.Port = selectedPort;
            p.UseVodka = selectedPort == "Vodka";
            Save();
        }

        // Publish the launcher activity as soon as the process starts, before any navigation.
        Log("Starting AlaskaLauncher " + ReleaseLine.Current, ConsoleLevel.Start);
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
    void Notice(string msg)
    {
        StatusBar.Visibility = Visibility.Visible;
        BusyBar.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        Status.Text = msg;
        Status.ToolTip = msg;
    }
    void Error(Exception ex)
    {
        TestFailure(ex);
        var message = ex is MissingModFileException ? T("Missing mod file") : ex.Message;
        Log("Error: " + message, ConsoleLevel.Error);
        Notice(message);
        try { Directory.CreateDirectory(Root); File.AppendAllText(Path.Combine(Root, "launcher.log"), DateTime.Now + " " + ex + "\n"); } catch (IOException) { }
        ErrorWindow(ex).ShowDialog();
    }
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
        if (Process.GetProcessesByName("vodka").Length > 0 || Process.GetProcessesByName("vodka-coop").Length > 0 ||
            Process.GetProcessesByName("vodka-launcher").Length > 0) throw new IOException(T("Close Vodka first."));
        if (Process.GetProcessesByName("victory-amd").Length > 0) throw new IOException(T("Close VIctory Bogdy first."));
        if (playing || Process.GetProcessesByName("larp").Length > 0) throw new IOException(T("Close LarpCity first."));
    }
    void Edit() { Idle(); if (busy) throw new IOException(T("Operation in progress.")); }
    void RequireRunner() { if (!Installed) throw new IOException(T("Install or locate LarpCity first.")); }
    void Go(string to)
    {
        try
        {
            if (!busy && page != to) StatusBar.Visibility = Visibility.Collapsed;
            modRefresh = null;
            homeUpdate = updateControls = null;
            entranceTarget = null;
            consoleLines = null;
            consoleScroll = null;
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
                case "Mods": Mods(false); break;
                case "AddMods": Mods(true); break;
                case "Saves": SavesList(); break;
                case "Tools": Tools(); break;
                case "Downloads": Downloads(); break;
                case "Multiplayer": Add(EmptyState("user-group",T("Coming soon"))); break;
                case "Changelog": ChangeLogPage(); break;
                default: AccountPage(); break;
            }
            UpdatePortSwitcher();
            AnimatePageEntrance();
        }
        catch (Exception ex) { Error(ex); }
    }
    Border EmptyState(string glyph,string text)
    {
        var line=TitleText(text,21);
        line.HorizontalAlignment=HorizontalAlignment.Center;
        line.TextAlignment=TextAlignment.Center;
        line.Margin=new(0,14,0,0);
        var content=Stack(Glyph(glyph,34),line);
        content.VerticalAlignment=VerticalAlignment.Center;
        return new Border { Background=Shade("#1C2433","#151B24"),BorderBrush=B("Edge"),
            BorderThickness=new(1),CornerRadius=new(15),Child=content,MinHeight=206,Margin=new(0,6,0,12) };
    }
}
