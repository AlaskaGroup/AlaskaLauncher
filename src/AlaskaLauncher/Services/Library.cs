using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace AlaskaLauncher.Services;

internal sealed class Preferences
{
    public int Schema { get; set; } = 1;
    public string Name { get; set; } = "Player";
    public string Game { get; set; } = "";
    public string RunnerKey { get; set; } = "";
    public string Port { get; set; } = "LarpCity";
    public string SettingsPort { get; set; } = "";
    public string SavesPort { get; set; } = "";
    public bool UseVodka { get; set; }
    public string Folder { get; set; } = "";
    public bool Classic { get; set; } = true;
    public int LayoutRevision { get; set; }
    public bool DiscordEnabled { get; set; } = true;
    public bool CheckLauncherUpdates { get; set; } = true;
    public bool DownloadLauncherUpdates { get; set; } = true;
    public bool InstallLauncherUpdates { get; set; } = true;
    public bool Maximized { get; set; }
    public bool Compact { get; set; }
    public string Language { get; set; } = "en";
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public bool? Hungarian { get; set; }
    public bool Ready { get; set; }
    public bool Pin { get; set; } = true;
    public bool Favorite { get; set; }
    public bool AutoSave { get; set; } = true;
    public int Minutes { get; set; } = 10;
    public bool Safe { get; set; }
    public bool Hdr { get; set; }
    public double Scale { get; set; } = 1;
    public double Width { get; set; } = 1440;
    public double Height { get; set; } = 900;
    public long Seconds { get; set; }
    public DateTime? Last { get; set; }
    [JsonExtensionData] public Dictionary<string, JsonElement>? Extra { get; set; }

    static bool IsDiscordIdentity(string key) =>
        key.Equals("DiscordApplicationId", StringComparison.OrdinalIgnoreCase) ||
        key.Equals("DiscordClientId", StringComparison.OrdinalIgnoreCase) ||
        key.Equals("DiscordPublicKey", StringComparison.OrdinalIgnoreCase);

    public static Preferences Load(string path)
    {
        foreach (var file in new[] { path, path + ".bak" })
        {
            if (!File.Exists(file)) continue;
            try
            {
                var p = JsonSerializer.Deserialize<Preferences>(File.ReadAllText(file));
                if (p is null || p.Name is null || p.Game is null || p.Folder is null) continue;
                if (p.Schema > 1) throw new InvalidDataException("This profile requires a newer launcher.");
                p.Schema = 1;
                if (p.RunnerKey is not ("NVIDIA" or "AMD" or "ARC")) p.RunnerKey = "";
                if (p.Port is not ("LarpCity" or "Vodka" or "Victory")) p.Port = p.UseVodka ? "Vodka" : "LarpCity";
                if (p.SettingsPort is not ("LarpCity" or "Vodka" or "Victory")) p.SettingsPort = "";
                if (p.SavesPort is not ("LarpCity" or "Vodka" or "Victory")) p.SavesPort = "";
                p.UseVodka = p.Port == "Vodka";
                p.Classic = true;
                if (p.LayoutRevision == 0) { p.Compact = false; p.LayoutRevision = 1; }
                if (p.Hungarian == true) p.Language = "hu";
                p.Hungarian = null;
                // 0.1.3 disabled sharing until an ID was supplied. Keep deliberate opt-outs.
                if (p.Extra != null)
                {
                    if (p.Extra.TryGetValue("DiscordApplicationId", out var oldId) &&
                        oldId.ValueKind == JsonValueKind.String && string.IsNullOrWhiteSpace(oldId.GetString()))
                        p.DiscordEnabled = true;
                    foreach (var key in p.Extra.Keys.Where(IsDiscordIdentity).ToArray())
                        p.Extra.Remove(key);
                }
                if (p.Language is not ("de" or "hu" or "en")) p.Language = "en";
                p.Scale = Math.Clamp(p.Scale, .5, 1);
                if (file != path && File.Exists(path)) File.Move(path, path + Guid.NewGuid() + ".invalid");
                return p;
            }
            catch (JsonException) { }
        }
        if (File.Exists(path)) File.Move(path, path + Guid.NewGuid() + ".invalid");
        return new() { LayoutRevision = 1 };
    }
    public static void Write(string file, object data)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        string tmp = file + Guid.NewGuid() + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
        if (File.Exists(file)) File.Replace(tmp, file, file + ".bak");
        else File.Move(tmp, file);
    }
}

internal record Asset(string name, string browser_download_url, long size, string? digest)
{
    internal bool Pinned { get; init; }
    internal string? LocalFile { get; init; }
    internal string? LocalKey { get; init; }
    internal string? Platform => LocalKey!=null ? "Windows-"+LocalKey : Regex.Match(name, @"-windows(?:-(nvidia|amd|arc))?-FULL\.zip$", RegexOptions.IgnoreCase) is { Success: true } m
        && !name.Contains("linux", StringComparison.OrdinalIgnoreCase)
        ? "Windows-" + (m.Groups[1].Success ? m.Groups[1].Value.ToUpperInvariant() : "NVIDIA") : null;
}
internal record Release(string tag_name, bool prerelease, DateTime published_at, string? body, Asset[] assets)
{
    public Asset Select(Asset full, string runner, bool allowUpdate)
    {
        if (full.Platform == null || !assets.Contains(full)) throw new InvalidDataException("Invalid Windows build");
        if (allowUpdate && LarpCityBuild.CanUpdate(runner, full.Platform))
            return assets.FirstOrDefault(a => a.name.Equals(full.name[..^8] + "UPDATE.zip", StringComparison.OrdinalIgnoreCase)
                && a.digest?.StartsWith("sha256:") == true) ?? full;
        return full;
    }
}

internal static class Library
{
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(30) };
    static Library() => Http.DefaultRequestHeaders.UserAgent.ParseAdd("AlaskaLauncher/" + ReleaseLine.Current);
    public static Task<Release[]> Releases(CancellationToken token) =>
        Task.Run(LarpPackage.Bundled,token);

    public static async Task<Release> VodkaRelease(CancellationToken token) =>
        JsonSerializer.Deserialize<Release>(await Http.GetStringAsync("https://api.github.com/repos/skuza-oss/vodka/releases/latest", token))
        ?? throw new InvalidDataException("Vodka");

    public static async Task<Release> VictoryRelease(CancellationToken token)
    {
        var list = JsonSerializer.Deserialize<Release[]>(await Http.GetStringAsync("https://api.github.com/repos/ByBogdy/victory-bogdy/releases?per_page=10", token))
            ?? throw new InvalidDataException("Victory");
        return list.FirstOrDefault(r => !r.prerelease && r.assets.Any(IsVictoryZip))
            ?? throw new InvalidDataException("Victory");
    }

    public static bool IsVictoryZip(Asset a) =>
        a.name.StartsWith("victory-bogdy-", StringComparison.OrdinalIgnoreCase) &&
        a.name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) &&
        a.name.Contains("windows", StringComparison.OrdinalIgnoreCase);

    public static bool Keep(string path)
    {
        var p = path.Replace('\\', '/').ToLowerInvariant();
        return p.Split('/')[0] is "data" or "mods" or "saves" or "storage" or "logs" or "bin-disabled" or "cache"
            || p.StartsWith("bin/mods/") || p.StartsWith("saves.") || p.EndsWith(".ini")
            || p is "game-dir.txt" or "game-folder.txt" or "last-choice.txt";
    }

    public static async Task Install(Asset a, string version, string folder, string cache, Action idle, IProgress<long> progress, CancellationToken token,
        string? managedKey = null, string game = "")
    {
        bool vodka = managedKey == "Vodka";
        bool victory = managedKey == "Victory";
        bool valid=vodka ? a.name=="vodka-win64.zip" && a.LocalFile==null &&
            a.browser_download_url.StartsWith("https://github.com/skuza-oss/vodka/releases/download/",StringComparison.Ordinal)
            : victory ? IsVictoryZip(a) && a.LocalFile==null &&
            a.browser_download_url.StartsWith("https://github.com/ByBogdy/victory-bogdy/releases/download/",StringComparison.Ordinal)
            : managedKey!=null && a.Platform=="Windows-"+managedKey && (a.Pinned || a.LocalFile!=null);
        if (!valid || a.digest?.StartsWith("sha256:") != true || a.size <= 0)
            throw new InvalidDataException("Missing trusted digest or invalid package.");
        Directory.CreateDirectory(cache);
        var zip = Path.Combine(cache, Guid.NewGuid() + ".zip");
        try
        {
            using var response = a.LocalFile!=null ? null : await Http.GetAsync(a.browser_download_url, HttpCompletionOption.ResponseHeadersRead, token);
            response?.EnsureSuccessStatusCode();
            await using (var stream = a.LocalFile!=null ? File.OpenRead(a.LocalFile) : await response!.Content.ReadAsStreamAsync(token))
            await using (var file = new FileStream(zip, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 131072, true))
            {
                byte[] buffer = new byte[131072];
                while (await stream.ReadAsync(buffer, token) is int n && n > 0)
                {
                    if (file.Length + n > a.size) throw new InvalidDataException("Oversized download.");
                    await file.WriteAsync(buffer.AsMemory(0, n), token);
                    progress.Report(file.Position);
                }
                file.Position = 0;
                if (file.Length != a.size || !Convert.ToHexString(await SHA256.HashDataAsync(file, token)).Equals(a.digest[7..], StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("SHA-256 mismatch.");
            }
            var marker = vodka ? "vodka.exe" : victory ? "victory-amd.exe" : "bin/larp.exe";
            await Task.Run(() => RunnerPackage.Install(zip, folder, marker, Keep, stage =>
            {
                token.ThrowIfCancellationRequested();
                idle();
                File.WriteAllText(Path.Combine(stage, ".alaska-version"), version);
                if (managedKey != null) ManagedRunners.Prepare(stage, folder, managedKey, game);
            }), token);
        }
        catch (HttpRequestException ex) when (a.Pinned)
        {
            throw new IOException("LarpCity · " + (ex.StatusCode is { } code ? $"HTTP {(int)code}" : ex.HttpRequestError.ToString()));
        }
        catch (Exception ex) when (a.Pinned && ex is not OperationCanceledException and not InvalidDataException)
        {
            throw new IOException("LarpCity · " + ex.GetType().Name);
        }
        finally { File.Delete(zip); }
    }

    public static void Restore(string zip, string saves)
    {
        RunnerPackage.RequireRealFolder(saves);
        Directory.CreateDirectory(Path.GetDirectoryName(saves)!);
        var temp = saves + "-" + Guid.NewGuid();
        Directory.CreateDirectory(temp);
        using var archive = ZipFile.OpenRead(zip);
        foreach (var e in archive.Entries)
        {
            var name = e.FullName.Replace('\\', '/');
            if (!name.StartsWith("saves/") || name.Contains(':') || name.Split('/').Any(s => s is "." or ".."))
                throw new InvalidDataException("Unsafe save path.");
            if (name.EndsWith('/')) continue;
            var target = Path.GetFullPath(Path.Combine(temp, name[6..]));
            if (!target.StartsWith(temp + Path.DirectorySeparatorChar, StringComparison.Ordinal)) throw new InvalidDataException();
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            VerifiedZip.Extract(e, target, new byte[81920]);
        }
        if (!SaveScanner.Scan(temp).HasSaves) throw new InvalidDataException("No valid slots.");
        var previous = saves + ".before-" + Guid.NewGuid();
        if (Directory.Exists(saves)) Directory.Move(saves, previous);
        try { Directory.Move(temp, saves); }
        catch { if (Directory.Exists(previous)) Directory.Move(previous, saves); throw; }
    }
}
