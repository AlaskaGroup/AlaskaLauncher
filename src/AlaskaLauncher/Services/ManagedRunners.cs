using System.IO;
using System.Text.Json;

namespace AlaskaLauncher.Services;

internal static class ManagedRunners
{
    internal static readonly string[] Keys = ["NVIDIA","AMD","ARC"];
    const string Manifest = ".alaska-package.json";

    internal static string Folder(string root, string key)
    {
        if (key is "Vodka" or "Victory") return Path.Combine(root,"runners",key);
        if (!Keys.Contains(key)) throw new InvalidDataException("Unknown LarpCity build.");
        return Path.Combine(root, "runners", "LarpCity-" + key);
    }

    internal static bool Installed(string root, string key)
    {
        var folder = Folder(root,key);
        return File.Exists(Path.Combine(folder,Manifest)) && File.Exists(Path.Combine(folder,Executable(key)));
    }

    static string Executable(string key) => key switch { "Vodka" => "vodka.exe", "Victory" => "victory-amd.exe", _ => Path.Combine("bin","larp.exe") };

    internal static void Sync(string folder, string game)
    {
        if (string.IsNullOrEmpty(game)) return;
        RunnerPackage.RequireRealFolder(folder);
        var file = Path.Combine(folder,"game-dir.txt");
        if (new FileInfo(file).LinkTarget != null) throw new IOException(file);
        if (File.Exists(file) && File.ReadAllText(file).Trim() == game) return;
        var temp = file + "." + Guid.NewGuid().ToString("N");
        File.WriteAllText(temp,game);
        File.Move(temp,file,true);
    }

    internal static void SyncAll(string root, string game)
    {
        foreach (var key in Keys.Append("Vodka").Append("Victory"))
            if (Installed(root,key)) Sync(Folder(root,key),game);
    }

    static string[] Files(string folder)
    {
        var path = Path.Combine(folder,Manifest);
        if (new FileInfo(path).LinkTarget != null) throw new IOException(path);
        if (!File.Exists(path)) return [];
        return JsonSerializer.Deserialize<string[]>(File.ReadAllText(path)) ?? throw new InvalidDataException(path);
    }

    internal static void Prepare(string stage,string target,string key,string game)
    {
        if (key is "Vodka" or "Victory" ? !File.Exists(Path.Combine(stage,Executable(key))) :
            !Keys.Contains(key) || !string.Equals(LarpCityBuild.InstalledPlatform(stage),"Windows-"+key,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Unexpected LarpCity platform.");
        RunnerPackage.RequireRealFolder(target);
        var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (Directory.Exists(target)) files.UnionWith(Files(target));
        foreach (var path in Directory.EnumerateFiles(stage,"*",SearchOption.AllDirectories))
        {
            var name = Path.GetRelativePath(stage,path);
            if (!Library.Keep(name)) files.Add(name);
        }
        File.WriteAllText(Path.Combine(stage,Manifest),JsonSerializer.Serialize(files));
        Sync(stage,game);
    }

    // Only delete package files actually found under this variant. Never use a manifest entry as a path.
    internal static string? Remove(string root,string key,string game)
    {
        var folder = Folder(root,key);
        RunnerPackage.RequireRealFolder(folder);
        if (game.Length > 0 && (Path.GetFullPath(game)+Path.DirectorySeparatorChar)
            .StartsWith(folder+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
            throw new IOException("Move the game outside the runner folder first.");
        var files = Files(folder).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!files.Contains(Executable(key))) throw new InvalidDataException(Manifest);
        var backup = Path.Combine(root,"runner-backups",key+"-"+Guid.NewGuid().ToString("N"));
        RunnerPackage.RequireRealFolder(backup);
        Directory.CreateDirectory(Path.GetDirectoryName(backup)!);
        Directory.Move(folder,backup);
        void Clean(string dir)
        {
            foreach (var entry in new DirectoryInfo(dir).GetFileSystemInfos())
            {
                if ((entry.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                if (entry is DirectoryInfo) { Clean(entry.FullName); continue; }
                var name = Path.GetRelativePath(backup,entry.FullName);
                if (name == Manifest || name == "game-dir.txt" || (files.Contains(name) && !Library.Keep(name)))
                    entry.Delete();
            }
            if (!Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);
        }
        Clean(backup);
        return Directory.Exists(backup) ? backup : null;
    }
}
