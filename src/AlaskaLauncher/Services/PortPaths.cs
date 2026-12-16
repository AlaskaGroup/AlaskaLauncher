using System.IO;

namespace AlaskaLauncher.Services;

// Where the title keeps its settings and save tree for each port. Vodka keeps its
// data beside vodka.exe only when that folder already exists; otherwise its
// default is %LOCALAPPDATA%\larp\data. The other ports use a data folder in their
// runner directory.
internal static class PortPaths
{
    internal const string TitleId = "7952987A";

    internal static string Data(string port, string runner, string? localAppData = null) => port switch
    {
        "Vodka" => VodkaData(runner, localAppData),
        "LarpCity" or "Victory" => Path.Combine(runner, "data"),
        _ => throw new InvalidDataException("Unknown port.")
    };

    internal static string VodkaData(string runner, string? localAppData = null)
    {
        var beside = Path.Combine(runner, "data");
        if (Directory.Exists(beside)) return beside;
        var local = localAppData ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(local, "larp", "data");
    }

    internal static string Title(string data) => Path.Combine(data, TitleId);
    internal static string Saves(string data) => Path.Combine(Title(data), "saves");
    internal static string Settings(string data) => Path.Combine(Title(data), "settings.ini");
}
