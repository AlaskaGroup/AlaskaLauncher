using System.IO.Compression;

namespace AlaskaLauncher.Services;

/// <summary>Installs the 4PlayersCoop host files beside vodka.exe without the manual extraction step.</summary>
internal static class CoopInstaller
{
    internal const string Id = "vyksav/4PlayersCoop";
    internal static readonly string[] Files =
    [
        "Play-Coop.cmd",
        "PROVENANCE.json",
        "SHA256SUMS.txt",
        "scripts/launch-coop.ps1",
        "vodka-coop.exe",
        "runtime/shvi/coop.ini",
        "runtime/shvi/natives/1794606036.json",
        "runtime/shvi/plugins/story_probe.asi",
        "runtime/shvi/shvi_core.dll"
    ];

    internal static bool IsArchive(string package)
    {
        try
        {
            using var zip = ZipFile.OpenRead(package);
            var names = zip.Entries.Select(entry => entry.FullName.Replace('\\', '/')).ToHashSet(StringComparer.OrdinalIgnoreCase);
            return names.Contains("vodka-coop.exe") && names.Contains("scripts/launch-coop.ps1")
                && names.Contains("PROVENANCE.json") && names.Contains("runtime/shvi/shvi_core.dll");
        }
        catch (InvalidDataException) { return false; }
    }

    internal static void Install(string runner, ModLibrary store, string package, string version)
    {
        var existing = store.List().FirstOrDefault(p => p.Id.Equals(Id, StringComparison.OrdinalIgnoreCase));
        var temp = Directory.CreateDirectory(Path.Combine(runner, ".alaska-mods", "coop-setup-" + Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            ZipFile.ExtractToDirectory(package, temp);
            foreach (var name in Files)
                if (!File.Exists(Path.Combine(temp, name.Replace('/', '\\'))))
                    throw new InvalidDataException("4PlayersCoop package is incomplete: " + name);

            if (existing is { Enabled: false }) store.Remove(existing);
            foreach (var name in Files)
            {
                var source = Path.Combine(temp, name.Replace('/', '\\'));
                var target = Path.Combine(runner, name.Replace('/', '\\'));
                if (name == "runtime/shvi/coop.ini" && File.Exists(target)) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(source, target, true);
            }

            if (existing is { Enabled: true }) store.Relink(existing, version, [], Files);
            else store.Register(Id, version, [], Files);
        }
        finally
        {
            try { Directory.Delete(temp, true); } catch { }
        }
    }
}
