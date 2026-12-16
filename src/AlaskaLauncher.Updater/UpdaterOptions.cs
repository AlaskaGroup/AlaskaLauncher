using System.Globalization;

namespace AlaskaLauncher.Updater;

internal sealed record UpdaterOptions(
    int ProcessId,
    string SetupPath,
    string InstallDir,
    string LauncherPath,
    Version TargetVersion,
    string Sha256,
    string LogPath,
    bool Relaunch)
{
    internal static UpdaterOptions Parse(string[] args)
    {
        var remaining = args.ToList();
        var relaunch = !remaining.Remove("--no-launch");
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < remaining.Count; i += 2)
        {
            if (i + 1 >= remaining.Count || !remaining[i].StartsWith("--", StringComparison.Ordinal))
                throw new ArgumentException("Invalid updater arguments.");
            values[remaining[i][2..]] = remaining[i + 1];
        }

        string Get(string name) => values.TryGetValue(name, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value
            : throw new ArgumentException("Missing --" + name + ".");

        if (!int.TryParse(Get("pid"), NumberStyles.None, CultureInfo.InvariantCulture, out var pid) || pid <= 0)
            throw new ArgumentException("Invalid process id.");
        if (!Version.TryParse(Get("version"), out var version) ||
            version.Major < 0 || version.Minor < 0 || version.Build < 0 || version.Revision != -1)
            throw new ArgumentException("Invalid version.");
        var sha256 = Get("sha256");
        if (sha256.Length != 64 || !sha256.All(Uri.IsHexDigit))
            throw new ArgumentException("Invalid SHA-256.");
        var installDir = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Get("install-dir")));
        return new UpdaterOptions(
            pid,
            Path.GetFullPath(Get("setup")),
            installDir,
            Path.GetFullPath(Get("launcher")),
            version,
            sha256,
            Path.GetFullPath(Get("log")),
            relaunch);
    }
}
