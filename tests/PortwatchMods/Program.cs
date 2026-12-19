// SPDX-License-Identifier: GPL-2.0-only
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using AlaskaLauncher.Services;

int checks = 0;
void Check(bool ok, string message)
{
    if (!ok) throw new Exception(message);
    checks++;
}
void Reject(Action action, string message)
{
    try { action(); }
    catch (Exception ex) when (ex is IOException or InvalidDataException or BadImageFormatException or OperationCanceledException)
    {
        checks++;
        return;
    }
    throw new Exception(message);
}

static JsonElement Json(string text) => JsonSerializer.Deserialize<JsonElement>(text);
var file = Json("""
    {"mods":[{"id":"one","repo":"sample/One","name":"One","category":"menus",
      "gh":{"description":"Photo mode","release":{"tag":"v1"},"stars":12}},
      {"id":"removed","repo":"sample/gone","name":"Removed","hidden":true},
      {"id":"archived","repo":"sample/old","name":"Archive","gh":{"archived":true}},
      {"id":"previous","repo":"sample/previous","name":"No longer listed"}]}
    """);
var live = Json("""
    {"mods":[{"id":"one","name":"First","status":"listed","category":"menus","also":["fun"],
      "repo":"sample/One","repoUrl":"file:///bad","releases":[{"externalUrl":"file:///bad"}],
      "likes":11,"works":[{"build":"cnf","name":"LarpCity","yes":3,"n":4},{"build":"vodka","name":"Vodka","yes":2,"n":4},{"build":"invalid","yes":4,"n":1}]},
      {"id":"one","name":"Duplicate","status":"listed","repo":"other/duplicate"},
      {"id":"other","name":"Launcher","status":"listed","repo":"sample/launcher","category":"launchers"},
      {"id":"removed","repo":"sample/gone","name":"Removed","status":"listed"},
      {"id":"archived","repo":"sample/old","name":"Archive","status":"listed"},
      {"id":"unsafe","repo":"example/../bad","name":"Unsafe","status":"listed"},
      {"id":"draft","repo":"sample/pending","name":"Pending","status":"nominated"},null,42]}
    """);
var catalog = PortwatchCatalog.Parse(file, live);
Check(catalog.Mods.Count == 2 && !catalog.SnapshotOnly, "Unlisted, hidden, archived, malformed or duplicate entries leaked.");
var mod = catalog.Mods.First();
Check(mod.Name == "First" && mod.Likes == 11 && mod.Version == "v1" && mod.Stars == 12, "Feed join failed.");
Check(mod.Matches("PHOTO", "fun", "cnf") && mod.Matches("samPle", null, null), "Search or secondary categories failed.");
Check(!mod.Matches("", "fun", "vodka") && !mod.Matches("", null, "missing") && mod.Reports.Count == 2, "Bad compatibility filter.");
Check(mod.RepoUrl == "https://github.com/sample/One" && mod.ProjectUrl.EndsWith("/mods/#one"), "Unsafe project URL.");
Check(!catalog.Mods[1].CanCheckRelease, "Launcher offered as a mod.");
Check((mod with { Name = "Kerosene" }).BuiltIn == null, "A display name selected a built-in command.");
Check((mod with { Repo = "Sumo1433/SumoNoir-Achievements" }).BuiltIn == "SumoNoir Achievements", "Achievements should use its own installer.");
Check((mod with { Repo = "kunaiss/GTA-6-Custom-Radio-Station" }).BuiltIn == "Custom Radio", "Radio should use its own installer.");
Check((mod with { Repo = "joeplenty/menyoo-dx12" }).CanCheckRelease, "Menyoo release is available to the launcher's installer.");
Check(!(mod with { Host = "gitlab.com" }).CanCheckRelease, "Unrecognized forge treated as GitHub.");
Check(PortwatchCatalog.Parse(file, default) is { SnapshotOnly: true, Mods.Count: 2 }, "Snapshot fallback.");
Check(PortwatchCatalog.Parse(default, live).Mods.Count == 4, "Live-only feed.");
Reject(() => PortwatchCatalog.Parse(default, default), "Outage appeared as an empty catalog.");

PortwatchAsset Asset(string name) => new("sample/One", "v1", name, 1000, new string('a', 64));
PortwatchAsset Pick(PortwatchMod item, params string[] names) => PortwatchClient.PickPrimaryAsset(item, names.Select(Asset))!;
var viva = mod with { Name = "Vice Living", Repo = "pictoe/vice-living" };
Check(Pick(viva, "CharacterCreator.zip", "ViceLiving-ReVIve-loader.zip", "ViceLiving.zip").Name == "ViceLiving.zip",
    "a component archive was chosen instead of the main Vice Living archive");
var skyline = mod with { Name = "Skyline Menu", Repo = "IamN4m3l3ss/Skyline-Menu" };
Check(Pick(skyline, "Skyline-PengVIn.zip", "Skyline-VISE.zip", "Skyline.zip").Name == "Skyline.zip",
    "port specific Skyline component was chosen");
var peds = mod with { Name = "VicePeds", Repo = "FrosttysBots/VicePeds" };
Check(Pick(peds, "VicePeds-Importer-1.0.3.zip", "VicePeds-Mod-1.0.3.zip").Name == "VicePeds-Mod-1.0.3.zip",
    "importer archive was chosen instead of the mod");
var wheel = mod with { Name = "Radio Wheel", Repo = "qub3d2/gta6-radio-wheel" };
Check(Pick(wheel, "RadioWheel-v0.11.1-with-menyoo-page.zip", "RadioWheel-v0.11.1.zip").Name == "RadioWheel-v0.11.1.zip",
    "Menyoo specific asset was chosen instead of the plain one");
var rpc = mod with { Name = "GTA VI RPC", Repo = "c4k3ss/GTA-VI-RPC" };
Check(Pick(rpc, "vi_rpc.asi", "vi_rpc.zip").Name == "vi_rpc.zip", "complete archive was not preferred on a name tie");
var update = mod with { Name = "Mimi's Police Overhaul", Repo = "Mimiasfff/Mimis-police-overhall" };
Check(Pick(update, "Mimi-Police-Settings-1.7.2-Complete.zip", "Mimi-Police-Settings-1.7.2-Update.zip").Name.EndsWith("Complete.zip"),
    "incremental update archive was chosen instead of the complete package");

byte[] script = "-- offline test fixture"u8.ToArray();
var hash = Convert.ToHexString(SHA256.HashData(script));
var release = $$"""
    {"tag_name":"v1","assets":[
      {"name":"demo.luau","size":{{script.Length}},"state":"uploaded","digest":"sha256:{{hash}}","browser_download_url":"https://untrusted.invalid"},
      {"name":"setup.exe","size":3,"state":"uploaded","digest":"sha256:{{hash}}"},
      {"name":"Project-SDK.zip","size":3,"state":"uploaded","digest":"sha256:{{hash}}"},
      {"name":"unverified.zip","size":3,"state":"uploaded"},
      {"name":"too-big.dll","size":999999999,"state":"uploaded","digest":"sha256:{{hash}}"}]}
    """;
var redirect = "https://release-assets.githubusercontent.com/package";
using var http = new HttpClient(new FakeHandler(uri => uri.AbsoluteUri switch
{
    "https://api.github.com/repos/sample/One/releases/latest" => new() { Content = new StringContent(release) },
    "https://github.com/sample/One/releases/download/v1/demo.luau" =>
        new(HttpStatusCode.Redirect) { Headers = { Location = new Uri(redirect) } },
    "https://release-assets.githubusercontent.com/package" => new() { Content = new ByteArrayContent(script) },
    _ => throw new Exception("Unexpected request " + uri)
}));
var client = new PortwatchClient(http);
var asset = (await client.ReleasesAsync(mod, default)).Single();
using (var download = await client.DownloadAsync(asset, null, default))
    Check(download.Length == script.Length && download.Position == 0, "Verified download could not be read.");
Reject(() => client.DownloadAsync(asset with { Size = 2 }, null, default).GetAwaiter().GetResult(), "Wrong size accepted.");
Reject(() => client.DownloadAsync(asset with { Sha256 = new string('0', 64) }, null, default).GetAwaiter().GetResult(), "Bad digest accepted.");
redirect = "https://release-assets.githubusercontent.com.invalid/package";
Reject(() => client.DownloadAsync(asset, null, default).GetAwaiter().GetResult(), "Untrusted redirect followed.");

static MemoryStream Archive(params (string Name, byte[] Content)[] entries)
{
    var stream = new MemoryStream();
    using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, true))
        foreach (var (name, content) in entries)
        {
            var entry = zip.CreateEntry(name, CompressionLevel.NoCompression);
            if (name.EndsWith("link.asi")) entry.ExternalAttributes = unchecked((int)0xa1ff0000);
            using var output = entry.Open();
            output.Write(content);
        }
    stream.Position = 0;
    return stream;
}

var temp = Directory.CreateTempSubdirectory("portwatch-test-");
try
{
    PortwatchRunner Fresh(string label)
    {
        var root = Path.Combine(temp.FullName, label);
        var bin = Directory.CreateDirectory(Path.Combine(root, "bin")).FullName;
        var exe = Path.Combine(bin, "larp.exe");
        File.WriteAllText(exe, "test");
        return new PortwatchRunner("cnf", "LarpCity", exe, Path.Combine(root, "mods"));
    }
    var runner = Fresh("runner");
    void Bad(string name, byte[] data)
    {
        using var zip = Archive((name, data));
        Reject(() => PortwatchPackage.Prepare(zip, "mod.zip", runner, default).Dispose(), "Accepted " + name);
    }
    foreach (string path in new[] { "../escape.luau", "scripts/../escape.luau", @"scripts\..\escape.luau",
        "scripts/stream:bad.luau", "C:/out.luau", "/out.luau", "scripts/NUL.luau", "mods/link.asi", "mods/fake.dll",
        "scripts/test.luau/../evil.luau", "scripts/unsafe\u202e.luau" }) Bad(path, script);
    Bad("scripts/error.luau", "<html>Error</html>"u8.ToArray());
    Bad("mods/fake.dll", script);
    Bad("mods/fake.asi", script);
    // Files which are not part of a game mod are left out, not an error about a custom setup.
    foreach (string path in new[] { "install.cmd", "mods/test.exe", "README.md", "source/only-source.luau", "phone-apps/install.py" })
        Bad(path, script);
    using (var duplicate = Archive(("scripts/Test.luau", script), ("scripts/test.luau", script)))
        Reject(() => PortwatchPackage.Prepare(duplicate, "mod.zip", runner, default).Dispose(), "Case collision accepted.");
    using (var damaged = Archive(("scripts/test.luau", script)))
    {
        damaged.GetBuffer()[damaged.GetBuffer().AsSpan().IndexOf(script)] ^= 1;
        Reject(() => PortwatchPackage.Prepare(damaged, "mod.zip", runner, default).Dispose(), "Corrupt ZIP accepted.");
    }

    // Scripts are installed under the selected runner's mods folder, never into the runner bin directory.
    var scriptRunner = Fresh("scripts");
    var scriptTarget = Path.Combine(scriptRunner.Mods!, "scripts", "example.luau");
    using (var sample = Archive(("Example/README.md", script), ("Example/bin/scripts/example.luau", script),
        ("Example/bin/scripts/lib/helpers.luau", script), ("Example/source/build.cmd", script)))
    using (var plan = PortwatchPackage.Prepare(sample, "demo.zip", scriptRunner, default))
    {
        Check(plan.Paths.Count() == 2 && plan.Paths.Contains(scriptTarget) && plan.UsesModsFolder, "Script archive did not route into mods.");
        Check(!Directory.Exists(Path.GetDirectoryName(scriptTarget)), "Preview changed folders.");
        var other = scriptRunner with { Name = "Other", Mods = Path.Combine(temp.FullName, "other", "mods") };
        Reject(() => plan.Install(() => other, default), "Stale runner accepted.");
        Reject(() => plan.Install(() => scriptRunner, new CancellationToken(true)), "Cancelled install succeeded.");
        int calls = 0;
        Reject(() => plan.Install(() => ++calls == 1 ? scriptRunner : null, default), "Changed runner after staging.");
        Check(!Directory.Exists(Path.GetDirectoryName(scriptTarget)), "Staging was not rolled back.");
        plan.Install(() => scriptRunner, default);
        Check(File.ReadAllBytes(scriptTarget).SequenceEqual(script)
            && File.Exists(Path.Combine(scriptRunner.Mods!, "scripts", "lib", "helpers.luau")), "Scripts misplaced.");
        var scriptRoot = Path.GetDirectoryName(scriptRunner.Mods!)!;
        Check(!Directory.Exists(other.Mods) && !Directory.Exists(Path.Combine(scriptRoot, "scripts"))
            && !Directory.Exists(Path.Combine(Path.GetDirectoryName(scriptRunner.Exe)!, "scripts"))
            && !File.Exists(Path.Combine(Path.GetDirectoryName(scriptRunner.Exe)!, "build.cmd")), "Unselected paths were written.");
        File.WriteAllText(scriptTarget, "player copy");
        Reject(() => plan.Install(() => scriptRunner, default), "Existing mod replaced.");
        Check(File.ReadAllText(scriptTarget) == "player copy", "Existing file was changed.");
    }

    // A local Windows library is a valid x64 PE fixture. It is copied as data and never loaded.
    var library = File.ReadAllBytes(OperatingSystem.IsWindows() ? Path.Combine(Environment.SystemDirectory, "version.dll") : typeof(PortwatchClient).Assembly.Location);
    // Build a PE DLL fixture in memory from the x64 test executable on non-Windows hosts.
    if (!OperatingSystem.IsWindows()) library[BitConverter.ToInt32(library, 60) + 23] |= 0x20;

    // Every loose asset and archive goes into the selected port's mods folder, whatever loader layout exists there.
    var single = Fresh("single");
    using (var flat = PortwatchPackage.Prepare(new MemoryStream(library), "fp_drivecam.dll", single, default))
        Check(flat.Paths.Single() == Path.Combine(single.Mods!, "fp_drivecam.dll") && flat.UsesModsFolder, "Direct DLL routing.");
    using (var asi = PortwatchPackage.Prepare(new MemoryStream(library), "Plugin.asi", single, default))
        Check(asi.Paths.Single() == Path.Combine(single.Mods!, "Plugin.asi"), "ASI must go into the mods folder without requiring ViceHook.");
    using (var loose = PortwatchPackage.Prepare(new MemoryStream(script), "loose.luau", single, default))
        Check(loose.Paths.Single() == Path.Combine(single.Mods!, "scripts", "loose.luau"), "Loose Luau script routing.");
    Reject(() => PortwatchPackage.Prepare(new MemoryStream(library), "mod.dll", single with { Mods = null }, default).Dispose(), "Unsupported DLL target.");
    Reject(() => PortwatchPackage.Prepare(new MemoryStream(library), "mod.dll", single with { Mods = single.Mods + "-elsewhere" }, default).Dispose(), "Non-mods folder accepted.");
    var x86 = library.ToArray();
    int offset = BitConverter.ToInt32(x86, 60) + 4;
    x86[offset] = 0x4c;
    x86[offset + 1] = 1;
    Reject(() => PortwatchPackage.Prepare(new MemoryStream(x86), "32-bit.dll", single, default).Dispose(), "32-bit.dll accepted");

    var nested = Fresh("nested");
    using (var zipped = Archive(("Larp/mods/FPV.dll", library), ("Larp/mods/FPV/lib.dll", library),
        ("Larp/mods/FPV/config.toml", script), ("licenses/README.txt", script)))
    using (var fpv = PortwatchPackage.Prepare(zipped, "fpv.zip", nested, default))
        Check(fpv.Paths.Count() == 3 && fpv.UsesModsFolder && fpv.Paths.Contains(Path.Combine(nested.Mods!, "FPV", "lib.dll"))
            && fpv.Paths.Contains(Path.Combine(nested.Mods!, "FPV.dll")), "Preserve nested DLL dependencies in mods.");

    using (var combined = Archive(("Flight-v1/bin/plugins/Flight.asi", library), ("Flight-v1/bin/plugins/Flight/Flight.ini", script),
        ("Flight-v1/bin/scripts/Flight.luau", script), ("Flight-v1/README.en.md", script)))
    using (var flight = PortwatchPackage.Prepare(combined, "Flight.zip", Fresh("flight"), default))
    {
        var target = Path.GetDirectoryName(flight.Paths.First())!;
        Check(flight.Paths.Count() == 3 && flight.UsesModsFolder, "Plugin and script files outside mods.");
        Check(flight.Paths.Contains(Path.Combine(target, "Flight.asi"))
            && flight.Paths.Contains(Path.Combine(target, "Flight", "Flight.ini"))
            && flight.Paths.Contains(Path.Combine(target, "scripts", "Flight.luau")), "VISE plugin layout was not flattened into mods.");
        Check(!flight.Paths.Any(p => p.StartsWith(Path.Combine(Path.GetDirectoryName(Fresh("flight").Exe)!, "plugins"), StringComparison.OrdinalIgnoreCase)),
            "A plugin was aimed at the runner executable folder.");
    }

    using (var plain = Archive(("Plain.asi", library), ("Plain/settings.ini", script), ("README.md", script), ("install.cmd", script)))
    using (var plainPlan = PortwatchPackage.Prepare(plain, "Plain.zip", Fresh("plain"), default))
    {
        var target = Path.GetDirectoryName(plainPlan.Paths.First())!;
        Check(plainPlan.Paths.Count() == 2 && plainPlan.Paths.Contains(Path.Combine(target, "Plain.asi"))
            && plainPlan.Paths.Contains(Path.Combine(target, "Plain", "settings.ini")), "Plain mod layout changed.");
    }

    // The release archive of Vice Living has README/LICENSE files beside mods/ and thousands of jpg assets inside it.
    var character = Fresh("character");
    using (var zipped = Archive(("LICENSE-Kerosene", script), ("README.md", script), ("mods/CharacterCreator.asi", library),
        ("mods/CharacterCreator/creator-catalog.tsv", script)))
    using (var characterPlan = PortwatchPackage.Prepare(zipped, "CharacterCreator.zip", character, default))
    {
        Check(characterPlan.Paths.Count() == 2 && characterPlan.UsesModsFolder
            && characterPlan.Paths.Contains(Path.Combine(character.Mods!, "CharacterCreator.asi"))
            && characterPlan.Paths.Contains(Path.Combine(character.Mods!, "CharacterCreator", "creator-catalog.tsv")),
            "The CharacterCreator layout was rejected as needing a custom setup.");
    }
    var living = Fresh("living");
    using (var zipped = Archive(("Install.cmd", script), ("install.ps1", script), ("LICENSE-Kerosene", script),
        ("README.md", script), ("phone-apps/install.py", script), ("mods/ViceLiving.asi", library),
        ("mods/ViceLiving/clothes.txt", script), ("mods/ViceLiving/phone/a.jpg", script)))
    using (var livingPlan = PortwatchPackage.Prepare(zipped, "ViceLiving.zip", living, default))
    {
        Check(livingPlan.Paths.Count() == 3 && livingPlan.UsesModsFolder
            && livingPlan.Paths.Contains(Path.Combine(living.Mods!, "ViceLiving.asi"))
            && livingPlan.Paths.Contains(Path.Combine(living.Mods!, "ViceLiving", "phone", "a.jpg")),
            "Vice Living mod tree, jpg assets or data text files were rejected.");
        livingPlan.Install(() => living, default);
        Check(File.Exists(Path.Combine(living.Mods!, "ViceLiving.asi"))
            && !File.Exists(Path.Combine(living.Mods!, "Install.cmd"))
            && !Directory.Exists(Path.Combine(living.Mods!, "phone-apps")), "Installer files leaked into mods.");
    }
    var large = Fresh("large");
    var bigEntries = new List<(string, byte[])>();
    for (int i = 0; i < 600; ++i) bigEntries.Add(($"mods/Big/art/a{i}.jpg", script));
    bigEntries.Add(("mods/Big.asi", library));
    bigEntries.Add(("mods/Big/data.txt", script));
    using (var zipped = Archive(bigEntries.ToArray()))
    using (var big = PortwatchPackage.Prepare(zipped, "Big.zip", large, default))
        Check(big.Paths.Count() == 602 && big.UsesModsFolder, "A mod with hundreds of assets was rejected.");
    var wide = Fresh("wide");
    var wideEntries = new List<(string, byte[])>();
    for (int i = 0; i < 600; ++i) wideEntries.Add(($"asset{i}.jpg", script));
    wideEntries.Add(("Wide.asi", library));
    using (var zipped = Archive(wideEntries.ToArray()))
    using (var widePlan = PortwatchPackage.Prepare(zipped, "Wide.zip", wide, default))
        Check(widePlan.Paths.Count() == 601 && widePlan.UsesModsFolder, "A flat mod with hundreds of assets was rejected.");

    var collision = Fresh("collision");
    using var hook = PortwatchPackage.Prepare(Archive(("mods/Plugin.asi", library), ("mods/Plugin/images/test.png", script)),
        "hook.zip", collision, default);
    var lateCopy = Path.Combine(collision.Mods!, "Plugin.asi");
    int lateCalls = 0;
    Reject(() => hook.Install(() =>
    {
        if (++lateCalls == 2) File.WriteAllText(lateCopy, "user copy");
        return collision;
    }, default), "A late collision was overwritten.");
    Check(File.ReadAllText(lateCopy) == "user copy" && !Directory.Exists(Path.Combine(collision.Mods!, "Plugin"))
        && !Directory.EnumerateFiles(collision.Mods!, "*.tmp").Any(), "Collision did not preserve player files and roll back staging.");

    if (args.Contains("--live"))
    {
        var real = new PortwatchClient();
        var listed = await real.FetchAsync(default);
        Console.WriteLine($"Portwatch returned {listed.Mods.Count} visible projects. Snapshot only: {listed.SnapshotOnly}.");
        // Explicit opt-in only. Preview against a synthetic runner without installing or executing the download.
        foreach (var repo in args.SkipWhile(arg => arg != "--live").Skip(1).Where(x => !x.StartsWith("--")).DefaultIfEmpty("pictoe/vice-living"))
        {
            var project = listed.Mods.Single(m => string.Equals(m.Repo, repo, StringComparison.OrdinalIgnoreCase));
            var releaseFile = PortwatchClient.PickPrimaryAsset(project, await real.ReleasesAsync(project, default))
                ?? throw new Exception("No primary asset for " + repo);
            using var fileStream = await real.DownloadAsync(releaseFile, null, default);
            using var preview = PortwatchPackage.Prepare(fileStream, releaseFile.Name, Fresh("live-" + repo.Replace('/', '-')), default);
            Check(preview.Paths.All(p => p.StartsWith(temp.FullName + Path.DirectorySeparatorChar) && !File.Exists(p)),
                "Preview must stay inside the fixture without installing.");
            Console.WriteLine($"Checked {project.Repo} {releaseFile.Tag} · {releaseFile.Name} · preview only: " +
                $"{preview.Paths.Count()} files, first {Path.GetFileName(preview.Paths.First())}");
        }
        if (args.Contains("--install"))
        {
            // Exercise the real ModLibrary path (including its registry) with a large downloaded archive.
            var repo = args.SkipWhile(arg => arg != "--live").Skip(1).FirstOrDefault(x => x.Contains('/'))
                ?? "pictoe/vice-living";
            var project = listed.Mods.Single(m => string.Equals(m.Repo, repo, StringComparison.OrdinalIgnoreCase));
            var releaseFile = PortwatchClient.PickPrimaryAsset(project, await real.ReleasesAsync(project, default))!;
            var downloaded = Path.Combine(temp.FullName, "live-download.zip");
            using (var stream = await real.DownloadAsync(releaseFile, null, default))
            using (var output = File.Create(downloaded))
                await stream.CopyToAsync(output);
            var installRoot = Path.Combine(temp.FullName, "live-install");
            var bin = Directory.CreateDirectory(Path.Combine(installRoot, "bin")).FullName;
            var exe = Path.Combine(bin, "larp.exe");
            File.WriteAllText(exe, "test");
            var store = new ModLibrary(installRoot, () => { },
                new PortwatchRunner("cnf", "LarpCity", exe, Path.Combine(installRoot, "mods")));
            string? shown = null;
            store.Install(downloaded, releaseFile.Tag, replace: project.Repo, preview: text => { shown = text; return true; });
            var installed = store.List().Single();
            Check(installed.Id == project.Repo && installed.Enabled && installed.Files.Count > 0, "Live archive was not registered.");
            Check(installed.Files.Keys.All(name => File.Exists(Path.Combine(installRoot, "mods", name))), "Live archive files are missing from mods.");
            Check(shown != null && shown.Split('\n').Length <= 33, "Preview was not summarised for a large archive.");
            Check(installed.Files.Keys.All(name => !name.Contains("..")), "Unsafe installed name.");
            store.Remove(installed);
            Check(store.List().Count == 0, "Live archive could not be removed.");
            Console.WriteLine($"Installed and removed {project.Repo} · {installed.Files.Count} files in the selected port's mods folder.");
        }
    }
}
finally { temp.Delete(recursive: true); }
Console.WriteLine($"Passed {checks} Portwatch catalog and install checks.");

sealed class FakeHandler(Func<Uri, HttpResponseMessage> respond) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) =>
        Task.FromResult(respond(request.RequestUri!));
}
