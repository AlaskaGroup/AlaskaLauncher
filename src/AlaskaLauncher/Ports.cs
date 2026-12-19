namespace AlaskaLauncher;

public partial class MainWindow
{
    static readonly string[] PortOrder = ["LarpCity", "Vodka", "Victory"];

    bool PortInstalled(string port) => port switch
    {
        "LarpCity" => Installed || ManagedRunners.Keys.Any(key => ManagedRunners.Installed(Root, key)),
        "Vodka" or "Victory" => ManagedRunners.Installed(Root, port),
        _ => false
    };

    List<string> InstalledPorts() => PortOrder.Where(PortInstalled).ToList();

    string PortFolder(string port) => port == "LarpCity" ? Runner : ManagedRunners.Folder(Root, port);
    string PortDataDir(string port) => PortPaths.Data(port, PortFolder(port));
    string PortSavesPath(string port) => PortPaths.Saves(PortDataDir(port));
    string PortSettingsPath(string port) => PortPaths.Settings(PortDataDir(port));

    void SelectPort(string port)
    {
        if (!PortKeys.Contains(port)) return;
        selectedPort = port;
        // The choice in the shared selector is also the port the home Play button
        // launches. Otherwise a setting edited here (resolution, mods, saves)
        // would be applied to one port while Play still started another.
        p.Port = port;
        p.UseVodka = port == "Vodka";
        p.SelectedPort = port;
        Save();
        Go(page);
    }

    void UpdatePortSwitcher()
    {
        var show = page is "Saves" or "Mods" or "AddMods" or "Game" or "Keys";
        PortSwitcher.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        if (!show) return;
        PortSwitcherContent.Children.Clear();
        var label = Txt(T("Port"), 12, "Soft");
        label.VerticalAlignment = VerticalAlignment.Center;
        label.Margin = new Thickness(0, 0, 6, 0);
        PortSwitcherContent.Children.Add(label);
        var picker = ChoiceButton(PortTitle(selectedPort), PortKeys.Select(x => (x, PortTitle(x))), SelectPort, 190,
            System.Windows.Controls.Primitives.PlacementMode.Top);
        picker.Width = 165;
        picker.Margin = new Thickness(0);
        picker.Padding = new Thickness(10, 5, 10, 5);
        PortSwitcherContent.Children.Add(picker);
    }

    string VodkaBindingsFile
    {
        get
        {
            var runner = ManagedRunners.Folder(Root, "Vodka");
            var title = PortPaths.Title(PortPaths.Data("Vodka", runner));
            var files = new List<string>();
            if (p.Game != "") files.Add(Path.Combine(p.Game, "bindings.ini"));
            files.Add(Path.Combine(title, "bindings.ini"));
            files.Add(Path.Combine(runner, "bindings.ini"));
            foreach (var file in files)
                if (File.Exists(file)) return file;
            return Path.Combine(runner, "bindings.ini");
        }
    }

    string PortControlsFile(string port)
    {
        if (port == "LarpCity") return ControlsFile;
        if (port == "Vodka") return VodkaBindingsFile;
        var runner = ManagedRunners.Folder(Root, port);
        var files = new List<string>();
        if (p.Game != "") files.Add(Path.Combine(p.Game, "bindings.ini"));
        files.Add(Path.Combine(runner, "bindings.ini"));
        files.Add(Path.Combine(PortPaths.Title(PortPaths.Data(port, runner)), "bindings.ini"));
        files.Add(Path.Combine(runner, "controls.ini"));
        foreach (var file in files)
            if (File.Exists(file)) return file;
        return Path.Combine(runner, "bindings.ini");
    }

    void RequirePort(string port)
    {
        if (!PortInstalled(port)) throw new IOException(T("Not installed"));
    }
}
