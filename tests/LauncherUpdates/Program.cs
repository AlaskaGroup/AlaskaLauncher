using System.Security.Cryptography;
using System.Text.Json;
using AlaskaLauncher.Services;
using AlaskaLauncher.Updater;

static void Check(bool ok, string description)
{
    if (!ok) throw new InvalidOperationException("FAILED: " + description);
    Console.WriteLine("ok   " + description);
}

static void Reject(Action action, string description)
{
    try
    {
        action();
        throw new InvalidOperationException("FAILED (accepted): " + description);
    }
    catch (Exception ex) when (ex is not InvalidOperationException)
    {
        Console.WriteLine("ok   " + description);
    }
}

var current = new Version(0, 2, 7);
var work = Path.Combine(Path.GetTempPath(), "LauncherUpdatesTest-" + Guid.NewGuid().ToString("N")[..8]);
Directory.CreateDirectory(work);
try
{
    var bytes = "a tiny verified update"u8.ToArray();
    var hash = Convert.ToHexString(SHA256.HashData(bytes));
    string Manifest(string version = "0.2.8", string? url = null, long? size = null,
        string? sha = null, string channel = "stable", int schema = 2, bool portable = false,
        string? notesUrl = null, bool omitInstaller = false, string? portableSha = null)
    {
        var manifest = new Dictionary<string, object?>
        {
            ["schema"] = schema,
            ["channel"] = channel,
            ["version"] = version,
            ["notesUrl"] = notesUrl,
        };
        if (!omitInstaller)
            manifest["installer"] = new Dictionary<string, object?>
            {
                ["url"] = url ?? "https://github.com/AlaskaGroup/AlaskaLauncher/releases/download/v0.2.8/AlaskaLauncher-0.2.8-win-x64-Setup.exe",
                ["size"] = size ?? bytes.Length,
                ["sha256"] = sha ?? hash
            };
        if (portable)
            manifest["portable"] = new Dictionary<string, object?>
            {
                ["url"] = "https://github.com/AlaskaGroup/AlaskaLauncher/releases/download/v0.2.8/AlaskaLauncher-0.2.8-win-x64-Portable.zip",
                ["size"] = 123,
                ["sha256"] = portableSha ?? new string('A', 64)
            };
        return JsonSerializer.Serialize(manifest);
    }

    Check(LauncherUpdate.Parse(Manifest(), current)?.Version == "0.2.8", "newer launcher update is accepted");
    Check(LauncherUpdate.Parse(Manifest(version: "0.2.7"), current) == null, "same version is not an update");
    Check(LauncherUpdate.Parse(Manifest(version: "0.2.6"), current) == null, "older version is not an update");
    Check(LauncherUpdate.Parse(Manifest(version: "0.3.0"), current)?.Version == "0.3.0", "newer release line is accepted");
    Check(LauncherUpdate.Parse(Manifest(version: "1.0.0"), current)?.Version == "1.0.0", "newer major version is accepted");
    Check(LauncherUpdate.Parse(Manifest(channel: "beta"), current) == null, "non-stable channel is ignored");
    Check(LauncherUpdate.Parse(Manifest(portable: true), current)?.Portable?.Size == 123, "portable artifact is optional and parsed");
    Check(LauncherUpdate.Parse(Manifest(notesUrl: "https://github.com/AlaskaGroup/AlaskaLauncher/releases/tag/v0.2.8"), current)?.NotesUrl != null,
        "release notes URL is parsed");

    Reject(() => LauncherUpdate.Parse(Manifest(schema: 1), current), "unknown feed schema is rejected");
    Reject(() => LauncherUpdate.Parse(Manifest(version: "0.2.08"), current), "non-canonical version is rejected");
    Reject(() => LauncherUpdate.Parse(Manifest(version: "0.2.8.1"), current), "four-part version is rejected");
    Reject(() => LauncherUpdate.Parse(Manifest(url: "http://example.org/Setup.exe"), current), "insecure installer URL is rejected");
    Reject(() => LauncherUpdate.Parse(Manifest(url: "file:///C:/Setup.exe"), current), "local installer URL is rejected");
    Reject(() => LauncherUpdate.Parse(Manifest(size: 0), current), "zero installer size is rejected");
    Reject(() => LauncherUpdate.Parse(Manifest(sha: "bad"), current), "invalid installer hash is rejected");
    Reject(() => LauncherUpdate.Parse(Manifest(omitInstaller: true), current), "missing installer is rejected");
    Reject(() => LauncherUpdate.Parse(Manifest(notesUrl: "http://example.org/notes"), current), "insecure notes URL is rejected");
    Reject(() => LauncherUpdate.Parse(Manifest(portable: true, portableSha: "bad"), current), "invalid portable hash is rejected");
    Reject(() => LauncherUpdate.Parse(Manifest(channel: "beta", schema: 1), current), "beta feed still validates schema");

    var installer = new LauncherUpdateFile
    {
        Url = "https://example.org/Setup.exe",
        Size = bytes.Length,
        Sha256 = hash.ToLowerInvariant()
    };
    var file = Path.Combine(work, "Setup.exe");
    File.WriteAllBytes(file, bytes);
    Check(LauncherUpdateDownloader.Matches(file, installer), "downloaded file matches size and hash");
    Check(LauncherUpdateDownloader.Matches(file, new LauncherUpdateFile { Url = installer.Url, Size = installer.Size, Sha256 = new string('0', 64) }) == false,
        "hash mismatch is rejected");
    Check(!LauncherUpdateDownloader.Matches(Path.Combine(work, "missing.exe"), installer), "missing download is rejected");
    var update = LauncherUpdate.Parse(Manifest(), current)!;
    Check(LauncherUpdateDownloader.TargetPath(work, update) ==
        Path.Combine(work, "updates", "0.2.8", "AlaskaLauncher-Setup.exe"), "downloaded update has a versioned target path");

    var optionsArgs = new[]
    {
        "--pid", "1234",
        "--setup", file,
        "--install-dir", Path.Combine(work, "install") + Path.DirectorySeparatorChar,
        "--launcher", Path.Combine(work, "Launcher.exe"),
        "--version", "0.2.8",
        "--sha256", hash,
        "--log", Path.Combine(work, "updater.log")
    };
    var options = UpdaterOptions.Parse(optionsArgs);
    Check(options.ProcessId == 1234 && options.TargetVersion == new Version(0, 2, 8), "updater helper options are parsed");
    Check(options.Relaunch, "updater helper relaunches after a manual update by default");
    Check(!UpdaterOptions.Parse(optionsArgs.Append("--no-launch").ToArray()).Relaunch,
        "updater helper supports silent install on exit without relaunch");
    Check(!options.InstallDir.EndsWith(Path.DirectorySeparatorChar), "install directory has no trailing separator");
    Reject(() => UpdaterOptions.Parse(optionsArgs[..^2]), "updater helper rejects missing values");
    Reject(() => UpdaterOptions.Parse(optionsArgs.Select(x => x == "1234" ? "0" : x).ToArray()), "updater helper rejects invalid process id");
    Reject(() => UpdaterOptions.Parse(optionsArgs.Select(x => x == "0.2.8" ? "new" : x).ToArray()), "updater helper rejects invalid version");
    Reject(() => UpdaterOptions.Parse(optionsArgs.Select(x => x == hash ? "bad" : x).ToArray()), "updater helper rejects invalid hash");

    Console.WriteLine("All launcher update checks passed.");
}
finally
{
    try { Directory.Delete(work, true); } catch { }
}
