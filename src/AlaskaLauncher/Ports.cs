namespace AlaskaLauncher;

public partial class MainWindow
{
    static readonly string[] SettingsPortOrder = ["LarpCity", "Vodka", "Victory"];
    static readonly string[] SavePortOrder = ["LarpCity", "Vodka", "Victory"];

    bool PortInstalled(string port) => port switch
    {
        "LarpCity" => Installed || ManagedRunners.Keys.Any(key => ManagedRunners.Installed(Root, key)),
        "Vodka" or "Victory" => ManagedRunners.Installed(Root, port),
        _ => false
    };

    List<string> InstalledPorts() => SettingsPortOrder.Where(PortInstalled).ToList();

    string PortFolder(string port) => port == "LarpCity" ? Runner : ManagedRunners.Folder(Root, port);
    string PortDataDir(string port) => PortPaths.Data(port, PortFolder(port));
    string PortSavesPath(string port) => PortPaths.Saves(PortDataDir(port));
    string PortSettingsPath(string port) => PortPaths.Settings(PortDataDir(port));

    string EditorPort
    {
        get
        {
            var ports = InstalledPorts();
            if (ports.Contains(p.SettingsPort)) return p.SettingsPort;
            if (ports.Contains(ActivePort)) return ActivePort;
            return ports.FirstOrDefault() ?? (SettingsPortOrder.Contains(p.SettingsPort) ? p.SettingsPort : ActivePort);
        }
    }

    string SavesPortChoice
    {
        get
        {
            if (SavePortOrder.Contains(p.SavesPort) &&
                (PortInstalled(p.SavesPort) || Directory.Exists(PortSavesPath(p.SavesPort)))) return p.SavesPort;
            if (PortInstalled(ActivePort) || Directory.Exists(PortSavesPath(ActivePort))) return ActivePort;
            return InstalledPorts().FirstOrDefault() ?? (SavePortOrder.Contains(p.SavesPort) ? p.SavesPort : "LarpCity");
        }
    }

    List<string> SavePorts()
    {
        var ports = SavePortOrder.Where(port => PortInstalled(port) || Directory.Exists(PortSavesPath(port))).ToList();
        var selected = SavesPortChoice;
        if (!ports.Contains(selected)) ports.Add(selected);
        return ports;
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
