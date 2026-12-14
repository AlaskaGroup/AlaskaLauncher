using AlaskaLauncher.Services;
using System.IO.Compression;
using System.Security.Cryptography;

var temp = Directory.CreateTempSubdirectory("alaska-").FullName;
void Check(bool ok, string name)
{
    if (!ok) throw new Exception(name);
    Console.WriteLine("OK " + name);
}
void Reject(Action action, string name)
{
    try { action(); } catch (Exception e) when (e is IOException or InvalidDataException) { Check(true, name); return; }
    throw new Exception(name);
}
try
{
    var folder = Path.Combine(temp, "Larp");
    if (args.Contains("--live"))
    {
        var releases = await Library.Releases(default);
        foreach (var key in ManagedRunners.Keys)
        {
            folder = ManagedRunners.Folder(temp,key);
            var r = releases.First(r=>!r.prerelease && r.assets.Any(a=>a.Platform=="Windows-"+key));
            var full = r.assets.First(a=>a.Platform=="Windows-"+key);
            Console.WriteLine(full.name);
            await Library.Install(full,r.tag_name,folder,temp,()=>{},new Progress<long>(),default,key,@"C:\Game");
            Check(ManagedRunners.Installed(temp,key),"live FULL "+r.tag_name+" "+key);
            Console.WriteLine(File.ReadLines(Path.Combine(folder,"BUILD.txt")).First());
            var update = r.Select(full, folder, true);
            Check(update != full, "live UPDATE candidate");
            var settings = Path.Combine(folder,"controls.ini");
            File.WriteAllText(settings,"profile=modern");
            await Library.Install(update,r.tag_name,folder,temp,()=>{},new Progress<long>(),default,key,@"C:\Game");
            Check(File.ReadAllText(settings)=="profile=modern","live UPDATE preserves controls");
        }
        ManagedRunners.SyncAll(temp,@"C:\New Game");
        foreach (var key in ManagedRunners.Keys)
        {
            folder = ManagedRunners.Folder(temp,key);
            Check(File.ReadAllText(Path.Combine(folder,"game-dir.txt"))==@"C:\New Game","shared path "+key);
            var backup = ManagedRunners.Remove(temp,key,@"C:\New Game");
            Check(!Directory.Exists(folder) && File.Exists(Path.Combine(backup!,"controls.ini")) &&
                !File.Exists(Path.Combine(backup!,"bin","larp.exe")),"live uninstall "+key);
        }
        return;
    }
    var config = Path.Combine(temp, "config.json");
    Check(Preferences.Load(config).Language=="en","English on first run");
    Reject(()=>ManagedRunners.Folder(temp,"../external"),"no arbitrary variant paths");
    foreach (var key in ManagedRunners.Keys)
    {
        var path = ManagedRunners.Folder(temp,key);
        var stage = Directory.CreateTempSubdirectory("stage-").FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(stage,"bin"));
            File.WriteAllText(Path.Combine(stage,"bin","larp.exe"),"test");
            File.WriteAllText(Path.Combine(stage,"BUILD.txt"),"LarpCity Windows "+key);
            ManagedRunners.Prepare(stage,path,key,"first");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            Directory.Move(stage,path);
        }
        finally { if (Directory.Exists(stage)) Directory.Delete(stage,true); }
        File.WriteAllText(Path.Combine(path,"settings.ini"),"saved");
    }
    ManagedRunners.SyncAll(temp,"second");
    foreach (var key in ManagedRunners.Keys)
    {
        var path=ManagedRunners.Folder(temp,key);
        Check(File.ReadAllText(Path.Combine(path,"game-dir.txt"))=="second","sync path "+key);
        Reject(()=>ManagedRunners.Remove(temp,key,Path.Combine(path,"game")),"protect nested game");
        var kept=ManagedRunners.Remove(temp,key,"");
        Check(!Directory.Exists(path) && File.Exists(Path.Combine(kept!,"settings.ini")) &&
            !File.Exists(Path.Combine(kept!,"bin","larp.exe")),"isolated uninstall "+key);
    }
    await DiscordChecks.Run(Path.Combine(temp,"discord.json"),Check);
    File.WriteAllText(config, """{"Hungarian":true}""");
    Check(Preferences.Load(config) is { Language:"hu", Hungarian:null, Classic:true, Compact:false }, "migrate Hungarian profile");
    File.WriteAllText(config, """{"Language":"de","Classic":false,"Compact":true}""");
    var migrated = Preferences.Load(config);
    Check(migrated is { Language:"de", Classic:true, Compact:false }, "start 0.1.2 in classic layout");
    migrated.Classic = false; migrated.Compact = true;
    Preferences.Write(config,migrated);
    Check(Preferences.Load(config) is { Language:"de", Classic:true, Compact:true }, "migrate modern layout and preserve collapsed sidebar");
    File.WriteAllText(config, """{"Language":"fr"}""");
    Check(Preferences.Load(config).Language == "en", "unsupported language fallback");
    var languages = new LanguageCatalog();
    Check(languages.Translate("de","Settings") == "Einstellungen" &&
        languages.Translate("hu","Settings") == "Beállítások" &&
        languages.Translate("en","Settings") == "Settings", "three bundled locales");
    var packs = new[]{"en","de","hu"}.Select(lang =>
    {
        using var stream = typeof(LanguageCatalog).Assembly.GetManifestResourceStream($"lang/{lang}.json")!;
        return System.Text.Json.JsonSerializer.Deserialize<Dictionary<string,string>>(stream)!;
    }).ToArray();
    Check(packs.All(pack => pack.Keys.Order().SequenceEqual(packs[0].Keys.Order()) &&
        pack.Values.All(value => !string.IsNullOrWhiteSpace(value))), "translation parity");
    File.WriteAllText(config, "{\"Schema\":0,\"future\":true}");
    var p = Preferences.Load(config);
    Check(p.Schema == 1 && p.Extra!.ContainsKey("future"), "schema and unknown fields");
    p.Name = "Alaska"; Preferences.Write(config, p); Preferences.Write(config, new Preferences());
    File.WriteAllText(config, "{");
    Check(Preferences.Load(config).Name == "Alaska", "recover backup");
    var fullAsset = new Asset("larp-windows-amd-FULL.zip", "", 1, "sha256:test");
    var patch = fullAsset with { name = "larp-windows-amd-UPDATE.zip" };
    var release = new Release("v1", false, DateTime.Today, null, [patch, fullAsset]);
    Check(release.Select(fullAsset, folder, true) == fullAsset, "clean install");
    Directory.CreateDirectory(Path.Combine(folder, "bin"));
    File.WriteAllText(Path.Combine(folder, "bin", "larp.exe"), "test");
    var build = Path.Combine(folder, "BUILD.txt");
    File.WriteAllText(build, "LarpCity Windows NVIDIA");
    Check(release.Select(fullAsset, folder, true) == fullAsset, "platform mismatch");
    File.WriteAllText(build, "LarpCity Windows AMD");
    Check(release.Select(fullAsset, folder, true) == patch, "matching UPDATE");
    Check((fullAsset with { name = "linux-FULL.zip" }).Platform == null, "Linux excluded");
    try { await Library.Releases(new CancellationToken(true)); throw new Exception("not cancelled"); }
    catch (OperationCanceledException) { Check(true, "cancel request"); }
    var native = File.ReadAllBytes(typeof(Plugin).Assembly.Location);
    native[BitConverter.ToInt32(native, 60) + 23] |= 0x20;
    var file = Path.Combine(temp, "Test.dll");
    File.WriteAllBytes(file, native);
    var mods = new ModLibrary(folder, () => { });
    var active = Path.Combine(folder, "mods", "Test.dll");
    mods.Install(file, "1");
    Check(File.Exists(active), "import");
    Check(GameCaption.Replace("Americans | LarpCity 60 fps") == "AlaskaLauncher | LarpCity 60 fps" &&
        GameCaption.Replace("Americas Launcher - GTA VI") == "AlaskaLauncher - GTA VI" &&
        GameCaption.Replace("Americas • 60 FPS") == "AlaskaLauncher • 60 FPS" &&
        GameCaption.Replace("AMERICAS") == "AlaskaLauncher" &&
        GameCaption.Replace("AmericasLauncher") == "AlaskaLauncher" &&
        GameCaption.Replace("Other - Americas") == "Other - Americas", "runner caption preserves stats");
    mods.CheckEnabledFiles(mods.List());
    File.Delete(active);
    void Missing(Action action)
    {
        try { action(); throw new Exception("missing plugin was ignored"); }
        catch (MissingModFileException ex)
        {
            Check(ex.Mod == "Test" && ex.FileName == "Test.dll", "report mod name and relative path");
        }
    }
    Missing(() => mods.CheckEnabledFiles(mods.List()));
    Missing(() => mods.Toggle(mods.List().Single(), ""));
    mods.Install(file, "1");
    mods.CheckEnabledFiles(mods.List());
    mods.Toggle(mods.List().Single(), "");
    Check(!File.Exists(active), "disable moves file");
    mods.CheckEnabledFiles(mods.List());
    mods.Install(file, "2");
    Check(!File.Exists(active) && !mods.List().Single().Enabled, "disabled update");
    mods.Toggle(mods.List().Single(), "");
    File.AppendAllText(active, "modified");
    Reject(() => mods.Remove(mods.List().Single()), "preserve changed file");
    File.WriteAllBytes(active, native);
    mods.Remove(mods.List().Single());
    Check(!File.Exists(active), "uninstall");
    var zip = Path.Combine(temp, "GeroMod6.zip");
    using (var z = ZipFile.Open(zip, ZipArchiveMode.Create))
        foreach (var name in new[] { "GeroMod6.asi", "ViceHook.dll", "GeroMod6Stuff/banner.png" })
        {
            using var output = z.CreateEntry("GeroMod6/" + name).Open();
            output.Write(native);
        }
    var trust = new Bundle("1", "test", "1.0.2.1", Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(zip))));
    Reject(() => mods.Install(zip, "1"), "reserved identity");
    Reject(() => mods.Install(zip, "1", trust, "other"), "incompatible");
    Reject(() => mods.Install(zip, "1", trust with { Sha256 = "" }, "test"), "digest");
    var conflict = Path.Combine(folder, "mods", "ViceHook.dll");
    File.WriteAllText(conflict, "existing");
    mods.Install(file, "1");
    Reject(() => mods.Install(zip, "1", trust, "test"), "conflicting dependency");
    Check(File.ReadAllText(conflict) == "existing" && !File.Exists(Path.Combine(folder, "mods", "GeroMod6.asi")), "rolled back");
    File.Delete(conflict);
    mods.Install(zip, "1", trust, "test");
    Plugin Official() => mods.List().Single(x => x.BuiltIn);
    Reject(() => mods.Remove(Official()), "protected");
    mods.Toggle(Official(), "test");
    mods.Install(zip, "2", trust, "test");
    Check(!Official().Enabled && File.Exists(conflict), "repair keeps disabled state and dependency");
    mods.Toggle(Official(), "test");
    Check(File.Exists(Path.Combine(folder, "mods", "GeroMod6.asi")), "re-enable");
    mods.Profile(new() { { "GeroMod6", false } }, "test");
    Check(!Official().Enabled, "profile switches off");
    mods.Profile(new() { { "GeroMod6", true } }, "test");
    Check(Official().Enabled, "profile switches on");
    var next = new Version(0,1,Version.Parse(ReleaseLine.Current).Build+1);
    string Manifest(string version, string url = "https://example.org/download") =>
        System.Text.Json.JsonSerializer.Serialize(new { Version = version, Url = url });
    Check(LauncherUpdate.Parse(Manifest(next.ToString()))?.Version == next.ToString(), "new launcher update");
    Check(LauncherUpdate.Parse(Manifest(ReleaseLine.Current)) == null, "no repeat update");
    Reject(() => LauncherUpdate.Parse(Manifest("0.2.0")), "unsupported release line");
    Reject(() => LauncherUpdate.Parse(Manifest(next.ToString(), "file:///C:/test.exe")), "reject local launch");
    Reject(() => LauncherUpdate.Parse(Manifest(next.ToString(), "http://example.org")), "reject insecure URL");
    Check(ReleaseLine.Accepts(next) && !ReleaseLine.Accepts(new Version(0,2,0)) &&
        !ReleaseLine.Accepts(new Version(1,0,0)) && !ReleaseLine.Accepts(Version.Parse(ReleaseLine.Current)), "only newer 0.1.x");
    var releasePin = new LocalRelease(next.ToString(), "bad", "");
    Reject(() => releasePin.Stage(zip, temp, default), "untrusted local update");
    var data = Directory.CreateDirectory(Path.Combine(folder, "saves", "user", "profile", "SARC0015", "v1")).FullName;
    var slot = Path.Combine(data, "1");
    File.WriteAllBytes(slot, new byte[296]);
    var saveZip = Path.Combine(temp, "backup.zip");
    SaveBackupStore.WriteZip(Path.Combine(folder, "saves"), saveZip);
    File.WriteAllText(slot, "later");
    Library.Restore(saveZip, Path.Combine(folder, "saves"));
    Check(new FileInfo(slot).Length == 296 && Directory.GetDirectories(folder, "saves.before-*").Length == 1, "restore keeps previous saves");
    var unsafeZip = Path.Combine(temp, "bad.zip");
    using (var z = ZipFile.Open(unsafeZip, ZipArchiveMode.Create)) z.CreateEntry("saves/../escape");
    Reject(() => Library.Restore(unsafeZip, Path.Combine(folder, "saves")), "reject traversal");
}
finally { Directory.Delete(temp, true); }
