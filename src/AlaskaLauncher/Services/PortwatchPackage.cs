// SPDX-License-Identifier: GPL-2.0-only
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace AlaskaLauncher.Services;

internal sealed record PortwatchRunner(string Build, string Name, string Exe, string? Mods, bool AllowPlugins = true)
{
    // Every native mod is installed into the selected runner's mods folder. The launcher
    // must never write into the game folder, next to the runner executable or another port.
    internal string Destination(string relative)
    {
        if (string.IsNullOrEmpty(Mods) || !Path.IsPathFullyQualified(Mods) ||
            !Path.GetFileName(Mods).Equals("mods", StringComparison.OrdinalIgnoreCase))
            throw new IOException("This runner has no dedicated mods folder.");
        string root = Path.GetFullPath(Mods);
        string target = Path.GetFullPath(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar)));
        if (!target.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("The archive contains a path outside the mods folder.");
        return target;
    }
}

/// <summary>Inspect the entire release in temporary files before asking to create anything under a runner.</summary>
internal sealed class PortwatchPackage : IDisposable
{
    private sealed record Part(string Relative, string Target, FileStream Content);
    private readonly List<Part> _parts = new();
    private readonly PortwatchRunner _runner;
    private PortwatchPackage(PortwatchRunner runner) => _runner = runner;
    private ISet<string>? owned;
    internal void CopyToStage(Action<string,Stream> copy)
    {
        foreach(var part in _parts)
        {
            part.Content.Position=0;
            copy(part.Target,part.Content);
        }
    }
    internal IEnumerable<string> Paths => _parts.Select(p => p.Target);
    internal bool UsesModsFolder => _runner.Mods != null &&
        Paths.All(path => path.StartsWith(Path.GetFullPath(_runner.Mods) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
    private const long ExpandedLimit = 512L * 1024 * 1024;
    private const int MaxFiles = 12000;
    private const int MaxEntries = 20000;
    private static readonly StringComparer IgnoreCase = StringComparer.OrdinalIgnoreCase;
    private static readonly Regex Device = new(@"^(?:con|prn|aux|nul|conin\$|conout\$|com[0-9¹²³]|lpt[0-9¹²³])(?:\.|$)",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
    // Folders which carry the same meaning inside a package. They are never a wrapper name.
    private static readonly HashSet<string> ContentRoots = new(StringComparer.OrdinalIgnoreCase)
        { "mods", "plugins", "scripts", "bin", "larp", "source", "src", "licenses", "license", "docs", "doc", "third_party", "third-party", "phone-apps" };
    private static readonly HashSet<string> IgnoredRoots = new(StringComparer.OrdinalIgnoreCase)
        { "source", "src", "licenses", "license", "docs", "doc", "third_party", "third-party", "phone-apps", "__macosx", ".git" };
    private static readonly HashSet<string> BlockedExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".exe", ".com", ".cmd", ".bat", ".ps1", ".psm1", ".psd1", ".msi", ".msp", ".scr", ".lnk", ".url", ".vbs", ".vbe",
          ".wsf", ".wsh", ".reg", ".inf", ".jar", ".py", ".pyw", ".sh", ".pif", ".cpl", ".msc", ".pdb", ".lib", ".exp", ".ilk",
          ".obj", ".o", ".a", ".so", ".dylib", ".elf" };
    private static readonly HashSet<string> CodeExtensions = new(StringComparer.OrdinalIgnoreCase) { ".dll", ".asi", ".luau", ".lua" };

    public void Dispose()
    {
        foreach (var part in _parts) part.Content.Dispose();
        _parts.Clear();
    }

    internal static PortwatchPackage Prepare(Stream file, string assetName, PortwatchRunner runner, CancellationToken token, ISet<string>? owned=null)
    {
        var package = new PortwatchPackage(runner){owned=owned};
        try
        {
            token.ThrowIfCancellationRequested();
            CheckLinks(runner.Exe);
            if (Path.GetExtension(assetName).Equals(".zip", StringComparison.OrdinalIgnoreCase))
            {
                using var zip = new ZipArchive(file, ZipArchiveMode.Read, leaveOpen: true);
                var entries = SelectFiles(zip);
                var buffer = new byte[81920];
                foreach (var (entry, relative) in entries)
                {
                    token.ThrowIfCancellationRequested();
                    using var input = entry.Open();
                    package.Add(relative, output => VerifiedZip.CopyChecked(entry, input, output, buffer));
                }
            }
            else
            {
                if (file.Length > ExpandedLimit || assetName != Path.GetFileName(assetName))
                    throw new InvalidDataException("The release file is not a valid mod package.");
                ValidatePath(assetName);
                package.Add(ScriptName(assetName), output => file.CopyTo(output));
            }
            if (package._parts.Count == 0) throw new InvalidDataException("No installable mod files were found in the package.");
            token.ThrowIfCancellationRequested();
            return package;
        }
        catch { package.Dispose(); throw; }
    }

    // ViceHook reads VISE Luau scripts from scripts/ inside the mods folder. Keep that
    // layout for loose scripts and for scripts the archive stored outside that folder.
    private static string ScriptName(string relative) =>
        Path.GetExtension(relative).ToLowerInvariant() is ".luau" or ".lua" &&
        !relative.StartsWith("scripts/", StringComparison.OrdinalIgnoreCase) ? "scripts/" + relative : relative;

    private static bool IsCode(string path) => CodeExtensions.Contains(Path.GetExtension(path));

    private static void ValidatePath(string path)
    {
        if (path.Length is 0 or > 240 || path.Split('/').Any(segment =>
            segment.Length == 0 || segment != segment.Trim() || segment.EndsWith('.') || segment.StartsWith('.') ||
            segment.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || Device.IsMatch(segment) ||
            segment.Any(c => char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.Format)))
            throw new InvalidDataException("The archive contains an unsafe file name.");
    }

    private static bool Documentation(string path)
    {
        if (path.Contains('/')) return false;
        var name = Path.GetFileNameWithoutExtension(path);
        return Path.GetExtension(path).Equals(".md", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("readme", StringComparison.OrdinalIgnoreCase) || name.StartsWith("license", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("licence", StringComparison.OrdinalIgnoreCase) || name.StartsWith("notice", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("changelog", StringComparison.OrdinalIgnoreCase) || name.StartsWith("change-log", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("changes", StringComparison.OrdinalIgnoreCase) || name.StartsWith("credits", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("third_party", StringComparison.OrdinalIgnoreCase) || name.StartsWith("third-party", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("contributing", StringComparison.OrdinalIgnoreCase) || name.StartsWith("copying", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("install", StringComparison.OrdinalIgnoreCase) || name.Equals("uninstall", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("sha256", StringComparison.OrdinalIgnoreCase);
    }

    private static List<(ZipArchiveEntry Entry, string Relative)> SelectFiles(ZipArchive zip)
    {
        if (zip.Entries.Count > MaxEntries) throw new InvalidDataException("Too many files in the mod archive.");
        var files = new List<(ZipArchiveEntry Entry, string Path)>();
        long total = 0;
        foreach (var entry in zip.Entries)
        {
            string path = entry.FullName.Replace('\\', '/');
            while (path.StartsWith("./", StringComparison.Ordinal)) path = path[2..];
            bool directory = path.EndsWith('/');
            ValidatePath(directory ? path[..^1] : path);
            int type = (entry.ExternalAttributes >> 16) & 0xf000;
            if ((entry.ExternalAttributes & (int)FileAttributes.ReparsePoint) != 0 || type is not (0 or 0x8000 or 0x4000))
                throw new InvalidDataException("The archive contains a link or a special file.");
            if (entry.Length > ExpandedLimit - total) throw new InvalidDataException("The mod archive is too large.");
            total += entry.Length;
            if (!directory) files.Add((entry, path));
        }
        if (files.Count == 0) throw new InvalidDataException("The mod archive is empty.");

        // A release often has one versioned wrapper folder. Never flatten arbitrary subdirectories.
        string first = files[0].Path.Split('/')[0];
        if (!ContentRoots.Contains(first) && files.All(x => x.Path.StartsWith(first + "/", StringComparison.OrdinalIgnoreCase)))
            if (files.Any(x => !x.Path[(first.Length + 1)..].Contains('/') && IsCode(x.Path[(first.Length + 1)..]) ||
                               ContentRoots.Contains(x.Path[(first.Length + 1)..].Split('/')[0])))
                files = files.Select(x => (x.Entry, x.Path[(first.Length + 1)..])).ToList();

        // Packages laid out for a port's mods folder keep only that folder. Installers,
        // readmes and phone-app tools beside it are not part of the game mod.
        string mods = files.Any(x => x.Path.StartsWith("larp/mods/", StringComparison.OrdinalIgnoreCase)) ? "larp/mods/" :
            files.Any(x => x.Path.StartsWith("mods/", StringComparison.OrdinalIgnoreCase)) ? "mods/" : "";
        if (mods.Length > 0)
            files = files.Where(x => x.Path.StartsWith(mods, StringComparison.OrdinalIgnoreCase))
                .Select(x => (x.Entry, x.Path[mods.Length..])).ToList();

        var result = new List<(ZipArchiveEntry, string)>();
        foreach (var (entry, raw) in files)
        {
            var relative = raw;
            if (mods.Length == 0)
            {
                if (relative.StartsWith("larp/", StringComparison.OrdinalIgnoreCase)) relative = relative[5..];
                if (relative.StartsWith("bin/", StringComparison.OrdinalIgnoreCase)) relative = relative[4..];
                if (relative.StartsWith("larp/", StringComparison.OrdinalIgnoreCase)) relative = relative[5..];
            }
            if (relative.Length == 0) continue;
            var top = relative.Split('/')[0];
            if (IgnoredRoots.Contains(top)) continue;
            if (BlockedExtensions.Contains(Path.GetExtension(relative))) continue;
            if (mods.Length == 0 && relative.StartsWith("plugins/", StringComparison.OrdinalIgnoreCase))
                relative = relative[8..];
            if (Documentation(relative)) continue;
            relative = ScriptName(relative);
            if (result.Count >= MaxFiles) throw new InvalidDataException("Too many files to install.");
            if (relative.Length == 0) continue;
            result.Add((entry, relative));
        }
        if (result.Count == 0) throw new InvalidDataException("No installable mod files were found in the package.");
        return result;
    }

    private void Add(string relative, Action<Stream> extract)
    {
        string target = _runner.Destination(relative);
        if (_parts.Any(p => IgnoreCase.Equals(p.Target, target))) throw new InvalidDataException("Duplicate mod file in the archive.");
        if(owned?.Contains(target)==true) CheckLinks(target); else CheckFree(target);
        var file = new FileStream(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()), FileMode.CreateNew,
            FileAccess.ReadWrite, FileShare.None, 81920, FileOptions.DeleteOnClose);
        _parts.Add(new(relative, target, file));
        extract(file);
        if (file.Length == 0)
        {
            if (IsCode(relative)) throw new InvalidDataException("A mod file is empty.");
            _parts.RemoveAt(_parts.Count - 1);
            file.Dispose();
            return;
        }
        file.Position = 0;
        switch (Path.GetExtension(relative).ToLowerInvariant())
        {
            case ".dll":
            case ".asi":
                ModPackage.CheckDll(file, requireX64: true);
                break;
            case ".luau":
                if (file.Length > 4 * 1024 * 1024) throw new InvalidDataException("The script is too large.");
                using (var reader = new StreamReader(file, new UTF8Encoding(false, true), false, leaveOpen: true))
                {
                    string text = reader.ReadToEnd().TrimStart();
                    if (text.Length == 0 || text.Contains('\0') || text.StartsWith('<')) throw new InvalidDataException("The script is not valid Luau source.");
                }
                break;
        }
    }

    private static void CheckFree(string path)
    {
        CheckLinks(path);
        if (File.Exists(path) || Directory.Exists(path))
            throw new IOException("This file already exists. No existing files will be replaced.\n" + path);
    }

    private static void CheckLinks(string path)
    {
        if (!Path.IsPathFullyQualified(path) || path.StartsWith(@"\\", StringComparison.Ordinal))
            throw new IOException("Select a local runner folder.");
        FileSystemInfo? part = new FileInfo(path);
        while (part != null)
        {
            if (part.LinkTarget != null || (part.Exists && (part.Attributes & FileAttributes.ReparsePoint) != 0))
                throw new IOException("Cannot install through a linked file or folder.\n" + part.FullName);
            part = part is DirectoryInfo dir ? dir.Parent : ((FileInfo)part).Directory;
        }
    }

    // The launcher re-resolves the selected runner both after confirmation and before publishing the staged files.
    internal void Install(Func<PortwatchRunner?> current, CancellationToken token)
    {
        var staged = new List<(string Temp, string Target)>();
        var added = new Stack<string>();
        var created = new Stack<string>();
        void Recheck()
        {
            token.ThrowIfCancellationRequested();
            if (_runner != current()) throw new IOException("The runner changed or is busy. Check the selection and try again.");
            CheckLinks(_runner.Exe);
            foreach (var part in _parts)
            {
                if (!IgnoreCase.Equals(_runner.Destination(part.Relative), part.Target))
                    throw new IOException("The runner’s mod loader changed. Review the files again.");
                CheckFree(part.Target);
            }
        }

        Recheck();
        try
        {
            foreach (var part in _parts)
            {
                token.ThrowIfCancellationRequested();
                CheckFree(part.Target);
                var parent = new DirectoryInfo(Path.GetDirectoryName(part.Target)!);
                var missing = new Stack<string>();
                for (var dir = parent; dir != null && !dir.Exists; dir = dir.Parent) missing.Push(dir.FullName);
                foreach (var dir in missing)
                {
                    Directory.CreateDirectory(dir);
                    created.Push(dir);
                }
                CheckFree(part.Target);
                var temp = Path.Combine(parent.FullName, Path.GetRandomFileName() + ".tmp");
                using var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                staged.Add((temp, part.Target));
                part.Content.Position = 0;
                part.Content.CopyTo(output);
            }
            Recheck();
            foreach (var (temp, target) in staged)
            {
                token.ThrowIfCancellationRequested();
                CheckFree(target);
                File.Move(temp, target); // No overwrite, including files created after the preview.
                added.Push(target);
            }
        }
        catch (Exception failure)
        {
            var remaining = new List<string>();
            foreach (var path in added.Concat(staged.Skip(added.Count).Select(p => p.Temp)))
            {
                try { CheckLinks(path); File.Delete(path); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { remaining.Add(path); }
            }
            foreach (var dir in created)
            {
                try { CheckLinks(dir); Directory.Delete(dir, recursive: false); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
            if (remaining.Count > 0)
                throw new IOException("Some new files could not be removed. Review these paths before retrying.\n" +
                    string.Join("\n", remaining), failure);
            throw;
        }
    }
}
