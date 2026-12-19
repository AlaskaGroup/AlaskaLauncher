using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;

namespace AlaskaLauncher.Services;

internal record Plugin(string Id, string Version, bool Enabled, Dictionary<string, string> Files, DateTime Updated, string? Build = null,
    Dictionary<string, string>? RootFiles = null, string? BundleHash = null)
{
    public bool BuiltIn => Id.Equals("GeroMod6", StringComparison.OrdinalIgnoreCase);
}
internal record Bundle(string Version, string Build, string GameVersion, string Sha256, string? VodkaBuild = null,
    bool VodkaInFrame = false)
{
    internal bool UsesVodkaOverlay => VodkaInFrame && VodkaBuild != null && Build == VodkaBuild;
    public Bundle? ForPort(string port) => port switch
    {
        "Vodka" when !string.IsNullOrWhiteSpace(VodkaBuild) => this with { Build = VodkaBuild },
        "LarpCity" => this,
        _ => null
    };
}

internal sealed class MissingModFileException(string mod, string file)
    : IOException($"Missing mod file: {mod} / {file}")
{
    internal string Mod { get; } = mod;
    internal string FileName { get; } = file;
}

internal sealed class ModLibrary(string runner, Action idle, PortwatchRunner? target = null)
{
    static readonly StringComparer Ignore = StringComparer.OrdinalIgnoreCase;
    string Root => Path.Combine(runner, ".alaska-mods");
    string Index => Path.Combine(Root, "registry.json");
    public List<Plugin> List() => File.Exists(Index) ? JsonSerializer.Deserialize<List<Plugin>>(File.ReadAllText(Index))
        ?? throw new InvalidDataException("Invalid mod index.") : [];
    Dictionary<string,string> MapFiles(IEnumerable<string> files, IEnumerable<Plugin> all, string? owner)
    {
        var map = new Dictionary<string, string>(Ignore);
        foreach (var raw in files)
        {
            var name = raw.Replace('\\', '/');
            if (name.StartsWith("bin/scripts/", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("bin/plugins/", StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Unsafe path.");
            if (map.ContainsKey(name)) continue;
            var path = Target(name, true);
            if (!File.Exists(path)) throw new FileNotFoundException("Mod file is missing.", name);
            if (all.Any(p => !Ignore.Equals(p.Id, owner) && p.Files.Keys.Any(file => Ignore.Equals(file, name))))
                throw new IOException("Another mod owns " + name);
            map.Add(name, Hash(path));
        }
        return map;
    }
    Dictionary<string,string> MapRootFiles(IEnumerable<string> files, IEnumerable<Plugin> all, string? owner)
    {
        var map = new Dictionary<string, string>(Ignore);
        foreach (var raw in files)
        {
            var name = ValidateName(raw);
            if (map.ContainsKey(name)) continue;
            var path = RootTarget(name, true);
            if (!File.Exists(path)) throw new FileNotFoundException("Mod file is missing.", name);
            if (all.Any(p => !Ignore.Equals(p.Id, owner) && p.RootFiles?.Keys.Any(file => Ignore.Equals(file, name)) == true))
                throw new IOException("Another mod owns " + name);
            map.Add(name, Hash(path));
        }
        return map;
    }
    public void Register(string id, string version, IEnumerable<string> files, IEnumerable<string>? rootFiles = null)
    {
        idle();
        RunnerPackage.RequireRealFolder(Root);
        Directory.CreateDirectory(Root);
        var all = List();
        if (all.Any(p => Ignore.Equals(p.Id, id))) throw new IOException("Mod already registered.");
        var map = MapFiles(files, all, null);
        var root = MapRootFiles(rootFiles ?? [], all, null);
        if (map.Count + root.Count == 0) throw new InvalidDataException("No mod files.");
        all.Add(new Plugin(id, version, true, map, DateTime.UtcNow, RootFiles: root.Count == 0 ? null : root));
        Preferences.Write(Index, all);
    }
    public void Relink(Plugin existing, string version, IEnumerable<string> files, IEnumerable<string>? rootFiles = null)
    {
        idle();
        RunnerPackage.RequireRealFolder(Root);
        if (!existing.Enabled) throw new IOException("Disabled mod cannot be relinked.");
        var all = List();
        var at = all.FindIndex(p => Ignore.Equals(p.Id, existing.Id) && p.Updated == existing.Updated && p.Enabled == existing.Enabled);
        if (at < 0) throw new IOException("Mod changed. Refresh first.");
        var map = MapFiles(files, all, existing.Id);
        var root = rootFiles == null ? existing.RootFiles : MapRootFiles(rootFiles, all, existing.Id);
        if (map.Count + (root?.Count ?? 0) == 0) throw new InvalidDataException("No mod files.");
        all[at] = existing with { Version = version, Files = map, RootFiles = root, Updated = DateTime.UtcNow };
        Preferences.Write(Index, all);
    }
    static string ValidateName(string name)
    {
        var normalized = name.Replace('\\', '/');
        if (normalized.Split('/').Any(s => s is "" or "." or ".." || s.Contains(':') || s.EndsWith(' ') || s.EndsWith('.')))
            throw new InvalidDataException("Unsafe path.");
        return normalized;
    }
    string RootTarget(string name, bool active)
    {
        var path = Path.GetFullPath(Path.Combine(active ? runner : Path.Combine(Root, "disabled-root"),
            ValidateName(name).Replace('/', Path.DirectorySeparatorChar)));
        RunnerPackage.RequireRealFolder(Path.GetDirectoryName(path)!);
        if (new FileInfo(path).LinkTarget != null) throw new IOException("Linked plugin.");
        return path;
    }
    string Target(string name, bool active)
    {
        var normalized = ValidateName(name);
        var external = normalized.StartsWith("bin/scripts/") || normalized.StartsWith("bin/plugins/");
        var path = Path.GetFullPath(Path.Combine(active ? (external ? runner : Path.Combine(runner, "mods")) : Path.Combine(Root, "disabled"),
            normalized.Replace('/', Path.DirectorySeparatorChar)));
        RunnerPackage.RequireRealFolder(Path.GetDirectoryName(path)!);
        if (new FileInfo(path).LinkTarget != null) throw new IOException("Linked plugin.");
        return path;
    }
    static string Hash(string path)
    {
        using var s = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(s));
    }
    static bool Active(Plugin p, string file) => p.Enabled || (p.BuiltIn && file != "GeroMod6.asi");
    public void CheckEnabledFiles(IEnumerable<Plugin> mods)
    {
        foreach (var mod in mods.Where(m => m.Enabled))
            foreach (var file in mod.Files.Keys)
                if (!File.Exists(Target(file, true)))
                    throw new MissingModFileException(mod.Id, file);
        foreach (var mod in mods.Where(m => m.Enabled))
            foreach (var file in mod.RootFiles?.Keys ?? Enumerable.Empty<string>())
                if (!File.Exists(RootTarget(file, true)))
                    throw new MissingModFileException(mod.Id, file);
    }

    public void Toggle(Plugin p, string build)
    {
        if (!p.Enabled && p.BuiltIn && p.Build != build) throw new IOException("Incompatible GeroMod6 build.");
        Apply(p, p with { Enabled = !p.Enabled }, null);
    }
    public void Profile(Dictionary<string, bool> states, string build)
    {
        var changed = new Stack<Plugin>();
        try
        {
            foreach (var p in List())
                if (states.TryGetValue(p.Id, out bool enabled) && enabled != p.Enabled)
                {
                    Toggle(p, build);
                    changed.Push(p with { Enabled = enabled });
                }
        }
        catch
        {
            while (changed.TryPop(out var previous)) Toggle(previous, build);
            throw;
        }
    }
    string SkipBundle => Path.Combine(Root,"skip-bundle");
    public bool BundleRemoved => File.Exists(SkipBundle);
    internal bool LocalBundlePresent => File.Exists(Target("GeroMod6.asi", true));
    static readonly string[] CoreFiles = ["GeroMod6.asi", "ViceHook.dll", "GeroMod6Stuff/banner.png"];
    const string Cards = "GeroMod6Stuff/Cards/";
    const string VodkaHook = "GeroMod6/Vodka/ViceHook.dll";

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern uint GetPrivateProfileInt(string section, string key, int fallback, string path);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool WritePrivateProfileString(string section, string key, string value, string path);

    void EnsureVodkaOverlay()
    {
        // ViceHook reads this file beside its DLL. It is editable and must not be
        // tracked as an immutable mod file or a key rebind would block upgrades.
        string ini = Target("ViceHook.ini", true);
        if (GetPrivateProfileInt("overlay", "in_frame", -1, ini) != uint.MaxValue) return;
        idle();
        if (!WritePrivateProfileString("overlay", "in_frame", "1", ini) ||
            GetPrivateProfileInt("overlay", "in_frame", 0, ini) != 1)
            throw new IOException("Could not enable the Vodka overlay in " + ini);
    }
    internal bool BundleComplete(Plugin? plugin) =>
        CoreFiles.All(name =>
            File.Exists(Target(name, plugin == null || Active(plugin, name))));
    internal void EnsureBundle(string package, Bundle bundle)
    {
        if (BundleRemoved) return;
        var old = List().FirstOrDefault(m => m.BuiltIn);
        if (old != null && old.Version == bundle.Version && old.Build == bundle.Build &&
            Ignore.Equals(old.BundleHash, bundle.Sha256) &&
            CoreFiles.All(old.Files.ContainsKey) && BundleComplete(old) &&
            old.Files.Keys.Where(k => k.StartsWith(Cards, StringComparison.Ordinal))
                .All(k => File.Exists(Target(k, Active(old, k)))))
        {
            if (bundle.UsesVodkaOverlay) EnsureVodkaOverlay();
            return;
        }
        Install(package, bundle.Version, bundle, bundle.Build);
    }
    public void Remove(Plugin p, bool confirmedBundle = false)
    {
        if (p.BuiltIn && !confirmedBundle) throw new IOException("Protected mod.");
        bool mark = p.BuiltIn && !BundleRemoved;
        if (mark)
        {
            RunnerPackage.RequireRealFolder(Root);
            File.Open(SkipBundle, FileMode.CreateNew).Dispose();
        }
        try { Apply(p, null, null); }
        catch { if (mark) File.Delete(SkipBundle); throw; }
    }
    public void Install(string package, string version, Bundle? trusted = null, string? build = null, string? replace = null, Func<string, bool>? preview = null)
    {
        idle();
        RunnerPackage.RequireRealFolder(Root);
        if (trusted == null && CoopInstaller.IsArchive(package))
        {
            if (target?.Build != "vodka") throw new IOException("4PlayersCoop v2.0.0 requires VODKA v0.7.3.");
            CoopInstaller.Install(runner, this, package, version);
            return;
        }
        if (trusted == null && MenyooInstaller.IsArchive(package))
        {
            MenyooInstaller.Install(runner, this, package, version);
            return;
        }
        var stage = Directory.CreateDirectory(Path.Combine(Root, Guid.NewGuid().ToString("N"))).FullName;
        var id = trusted != null ? "GeroMod6" : replace ?? Path.GetFileNameWithoutExtension(package);
        if (trusted == null && Ignore.Equals(id, "GeroMod6")) throw new IOException("Protected mod.");
        var old = List().SingleOrDefault(p => Ignore.Equals(p.Id, id));
        var files = new Dictionary<string, string>(Ignore);
        using var input = File.OpenRead(package);
        if (trusted != null)
        {
            if (string.IsNullOrWhiteSpace(build) || trusted.Build != build || trusted.GameVersion != "1.0.2.1" ||
                !Ignore.Equals(trusted.Sha256, Convert.ToHexString(SHA256.HashData(input)))) throw new IOException("Incompatible or unverified bundle.");
            input.Position = 0;
        }
        if (trusted == null)
        {
            var mods = Path.Combine(runner, "mods");
            var modTarget = target ?? new PortwatchRunner("larpcity", "LarpCity", Path.Combine(runner, "bin", "larp.exe"), mods);
            var owned = old?.Files.Keys.Select(name => Target(name, true)).ToHashSet(Ignore);
            using var pkg = PortwatchPackage.Prepare(input, Path.GetFileName(package), modTarget, default, owned);
            pkg.CopyToStage((path, stream) =>
            {
                var name = Path.GetRelativePath(runner, path).Replace('\\', '/');
                if (name.StartsWith("mods/")) name = name[5..];
                if (Ignore.Equals(Path.GetFileName(name), "GeroMod6.asi") || Ignore.Equals(Path.GetFileName(name), "ViceHook.dll")
                    || name.StartsWith("GeroMod6Stuff/", StringComparison.OrdinalIgnoreCase)) throw new IOException("Reserved component.");
                if (!Ignore.Equals(Target(name, true), path)) throw new IOException("Ambiguous plugin path: " + name);
                var dest = Path.Combine(stage, name);
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                using (var output = File.Open(dest, FileMode.CreateNew, FileAccess.Write)) stream.CopyTo(output);
                files.Add(name, Hash(dest));
            });
        }
        else
        {
            using var archive = new ZipArchive(input, ZipArchiveMode.Read, true);
            long remaining = 256 * 1024 * 1024;
            foreach (var e in archive.Entries)
            {
                if (e.Name == "" || e.Name.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)) continue;
                if ((remaining -= e.Length) < 0) throw new InvalidDataException("Package exceeds 256 MiB.");
                string name = e.FullName;
                if (name == VodkaHook)
                {
                    if (!trusted.VodkaInFrame) throw new InvalidDataException("Unexpected Vodka component.");
                    if (!trusted.UsesVodkaOverlay) continue;
                    name = "ViceHook.dll";
                }
                else if (trusted.UsesVodkaOverlay && name == "GeroMod6/ViceHook.dll") continue;
                if (name.StartsWith("GeroMod6/")) name = name[9..];
                if (!CoreFiles.Contains(name) && !System.Text.RegularExpressions.Regex.IsMatch(name,
                    @"\AGeroMod6Stuff/Cards/card_[a-f0-9]{20}\.png\z"))
                    throw new InvalidDataException("Unexpected file in trusted bundle.");
                var dest = Path.Combine(stage, name);
                VerifiedZip.Extract(e, dest, new byte[81920]);
                if (name is "GeroMod6.asi" or "ViceHook.dll")
                {
                    using var dll = File.OpenRead(dest);
                    ModPackage.CheckDll(dll, true);
                }
                files.Add(name, Hash(dest));
            }
        }
        if (files.Count == 0 || trusted != null && !CoreFiles.All(files.ContainsKey))
            throw new InvalidDataException("Unexpected package contents.");
        var cardCount = trusted == null ? 0 : files.Count - CoreFiles.Length;
        if (preview != null)
        {
            // Large texture packs (thousands of files) would otherwise create one UI
            // element per file. Show the first entries and the remaining count.
            var listed = files.Where(f => trusted == null || !f.Key.StartsWith(Cards, StringComparison.Ordinal))
                .Select(f => Target(f.Key, old == null || Active(old, f.Key)) + "  SHA256 " + f.Value).ToList();
            const int previewLimit = 30;
            var summary = string.Join("\n", listed.Take(previewLimit));
            if (listed.Count > previewLimit) summary += $"\n…  +{listed.Count - previewLimit} files";
            if (cardCount > 0) summary += $"\n{Cards}  ({cardCount} PNG)";
            if (!preview(summary))
            {
                Directory.Delete(stage, true);
                throw new OperationCanceledException();
            }
        }
        try
        {
            Apply(old, new(id, version, old?.Enabled ?? true, files, DateTime.UtcNow, trusted?.Build,
                BundleHash: trusted?.Sha256), stage, trusted != null && preview != null);
        }
        finally
        {
            if (Directory.Exists(stage)) Directory.Delete(stage, true);
        }
        if (trusted != null && BundleRemoved) File.Delete(SkipBundle);
        if (trusted?.UsesVodkaOverlay == true) EnsureVodkaOverlay();
    }

    // Move the old set aside first. Every move is reversible until the index commits.
    void Apply(Plugin? old, Plugin? next, string? stage, bool confirmedReplacement = false)
    {
        idle();
        RunnerPackage.RequireRealFolder(Root);
        var all = List();
        if (old != null && all.RemoveAll(x => Ignore.Equals(x.Id, old.Id) && x.Updated == old.Updated && x.Enabled == old.Enabled) != 1)
            throw new IOException("Mod changed. Refresh first.");
        var previous = Path.Combine(Root, "history", Guid.NewGuid().ToString("N"));
        var undo = new Stack<(string from, string to)>();
        var retainedCards = new HashSet<string>(Ignore);
        void Move(string from, string to)
        {
            RunnerPackage.RequireRealFolder(Path.GetDirectoryName(to)!);
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Move(from, to);
            undo.Push((to, from));
        }
        try
        {
            if (old != null)
                foreach (var (name, hash) in old.Files)
                {
                    var path = Target(name, Active(old, name));
                    if (!File.Exists(path))
                    {
                        // Missing files can be repaired or unregistered, but never toggled.
                        if (stage != null || next == null) continue;
                        throw new MissingModFileException(old.Id, name);
                    }
                    // A toggle only moves the ASI. Reuse matching previews on upgrades too.
                    if (old.BuiltIn && next?.BuiltIn == true && name.StartsWith(Cards, StringComparison.Ordinal)
                        && next.Files.TryGetValue(name, out var wanted) && wanted == hash &&
                        (stage == null || Hash(path) == hash))
                    {
                        retainedCards.Add(name);
                        continue;
                    }
                    if (Hash(path) != hash && !(confirmedReplacement && next!.Files.ContainsKey(name)))
                        throw new IOException("Modified file. Back it up and move it first: " + path);
                    Move(path, Path.Combine(previous, name));
                }
            if (old != null)
                foreach (var (name, hash) in old.RootFiles ?? [])
                {
                    var path = RootTarget(name, old.Enabled);
                    if (!File.Exists(path))
                    {
                        if (stage != null || next == null) continue;
                        throw new MissingModFileException(old.Id, name);
                    }
                    if (Hash(path) != hash) throw new IOException("Modified file. Back it up and move it first: " + path);
                    Move(path, Path.Combine(previous, "root", name));
                }
            if (next != null)
            {
                foreach (var name in next.Files.Keys)
                {
                    if (all.Any(x => x.Files.Keys.Contains(name, Ignore))) throw new IOException("Another mod owns " + name);
                    if (retainedCards.Contains(name)) continue;
                    var destination = Target(name, Active(next, name));
                    if (stage != null && next.BuiltIn && File.Exists(destination))
                    {
                        // Adopt matching manual copies. Keep other files untouched until confirmed.
                        if (Ignore.Equals(Hash(destination), next.Files[name])) continue;
                        if (!confirmedReplacement) throw new IOException("Local GeroMod6 file differs: " + destination);
                        Move(destination, Path.Combine(previous, "local", name));
                    }
                    Move(Path.Combine(stage ?? previous, name), destination);
                }
                foreach (var name in next.RootFiles?.Keys ?? Enumerable.Empty<string>())
                {
                    if (all.Any(x => x.RootFiles?.Keys.Any(file => Ignore.Equals(file, name)) == true))
                        throw new IOException("Another mod owns " + name);
                    Move(Path.Combine(stage ?? previous, "root", name), RootTarget(name, next.Enabled));
                }
                all.Add(next);
            }
            Preferences.Write(Index, all);
        }
        catch
        {
            while (undo.TryPop(out var m)) File.Move(m.from, m.to);
            throw;
        }
    }
}
