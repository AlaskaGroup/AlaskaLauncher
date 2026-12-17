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
    if (args.Contains("--vodka"))
    {
        var vodka = ManagedRunners.Folder(temp, "Vodka");
        await VodkaRuntimes.InstallAsync(vodka, status => Console.WriteLine("Vodka runtime   " + status), default);
        foreach (var component in VodkaRuntimes.Components)
            foreach (var runtimeFile in component.Files)
                Check(File.Exists(Path.Combine(vodka, component.Folder, runtimeFile.Path)), "vodka runtime " + component.Key + " / " + runtimeFile.Path);
        await VodkaRuntimes.InstallAsync(vodka, _ => { }, default);
        var vodkaRelease = await Library.VodkaRelease(default);
        var vodkaPackage = vodkaRelease.assets.Single(a => a.name == "vodka-win64.zip");
        await Library.Install(vodkaPackage, vodkaRelease.tag_name, vodka, temp, () => { }, new Progress<long>(), default, "Vodka", "");
        Check(ManagedRunners.Installed(temp, "Vodka"), "vodka installed after runtimes");
        foreach (var component in VodkaRuntimes.Components)
            foreach (var runtimeFile in component.Files)
                Check(File.Exists(Path.Combine(vodka, component.Folder, runtimeFile.Path)), "runtimes kept " + component.Key + " / " + runtimeFile.Path);
        Console.WriteLine("Vodka runtimes and package installed: " + vodkaRelease.tag_name);
        return;
    }
    var folder = Path.Combine(temp, "Larp");
    if (args.Contains("--live"))
    {
        var releases = await Library.Releases(default);
        var liveKeys = ManagedRunners.Keys.Where(key=>releases.Any(r=>r.assets.Any(a=>a.Platform=="Windows-"+key))).ToArray();
        Check(liveKeys.Length>0,"configured LarpCity downloads");
        foreach (var key in liveKeys)
        {
            folder = ManagedRunners.Folder(temp,key);
            var r = releases.First(r=>!r.prerelease && r.assets.Any(a=>a.Platform=="Windows-"+key));
            var full = r.assets.First(a=>a.Platform=="Windows-"+key);
            Console.WriteLine(full.name);
            await Library.Install(full,r.tag_name,folder,temp,()=>{},new Progress<long>(),default,key,@"C:\Game");
            Check(ManagedRunners.Installed(temp,key),"live FULL "+r.tag_name+" "+key);
            Console.WriteLine(File.ReadLines(Path.Combine(folder,"BUILD.txt")).First());
            var update = r.Select(full, folder, true);
            Check(update == full, "full mirror package");
            var settings = Path.Combine(folder,"controls.ini");
            File.WriteAllText(settings,"profile=modern");
            await Library.Install(update,r.tag_name,folder,temp,()=>{},new Progress<long>(),default,key,@"C:\Game");
            Check(File.ReadAllText(settings)=="profile=modern","live UPDATE preserves controls");
        }
        ManagedRunners.SyncAll(temp,@"C:\New Game");
        foreach (var key in liveKeys)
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
    var victoryPath=ManagedRunners.Folder(temp,"Victory");
    var victoryStage=Directory.CreateDirectory(Path.Combine(temp,"victory-stage")).FullName;
    Reject(()=>ManagedRunners.Prepare(victoryStage,victoryPath,"Victory","first"),"reject missing victory-amd.exe");
    File.WriteAllText(Path.Combine(victoryStage,"victory-amd.exe"),"test");
    ManagedRunners.Prepare(victoryStage,victoryPath,"Victory","first");
    Directory.Move(victoryStage,victoryPath);
    File.WriteAllText(Path.Combine(victoryPath,"settings.ini"),"saved");
    ManagedRunners.SyncAll(temp,"second");
    Check(ManagedRunners.Installed(temp,"Victory") && File.ReadAllText(Path.Combine(victoryPath,"game-dir.txt"))=="second","Victory sync");
    var victoryBackup=ManagedRunners.Remove(temp,"Victory","");
    Check(!Directory.Exists(victoryPath) && File.Exists(Path.Combine(victoryBackup!,"settings.ini")) &&
        !File.Exists(Path.Combine(victoryBackup!,"victory-amd.exe")),"Victory uninstall keeps settings");
    var vodkaPath=ManagedRunners.Folder(temp,"Vodka");
    var vodkaStage=Directory.CreateDirectory(Path.Combine(temp,"vodka-stage")).FullName;
    Reject(()=>ManagedRunners.Prepare(vodkaStage,vodkaPath,"Vodka","first"),"reject missing vodka.exe");
    File.WriteAllText(Path.Combine(vodkaStage,"vodka.exe"),"test");
    ManagedRunners.Prepare(vodkaStage,vodkaPath,"Vodka","first");
    Directory.Move(vodkaStage,vodkaPath);
    File.WriteAllText(Path.Combine(vodkaPath,"settings.ini"),"saved");
    ManagedRunners.SyncAll(temp,"second");
    Check(ManagedRunners.Installed(temp,"Vodka") && File.ReadAllText(Path.Combine(vodkaPath,"game-dir.txt"))=="second","Vodka sync");
    var vodkaBackup=ManagedRunners.Remove(temp,"Vodka","");
    Check(!Directory.Exists(vodkaPath) && File.Exists(Path.Combine(vodkaBackup!,"settings.ini")) &&
        !File.Exists(Path.Combine(vodkaBackup!,"vodka.exe")),"Vodka uninstall keeps settings");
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
    var packagePath=Path.Combine(temp,"custom.zip");
    using (var z=ZipFile.Open(packagePath,ZipArchiveMode.Create))
    {
        using (var w=new StreamWriter(z.CreateEntry("wrap/BUILD.txt").Open())) w.WriteLine("LarpCity v1.3.1 Windows NVIDIA");
        using (var w=new StreamWriter(z.CreateEntry("wrap/bin/larp.exe").Open())) w.Write("fixture");
    }
    var localRelease=await LarpPackage.FromZip(packagePath,"NVIDIA",default);
    var localAsset=localRelease.assets.Single();
    Check(localRelease.tag_name=="v1.3.1" && localAsset.Platform=="Windows-NVIDIA","read local package");
    Reject(()=>LarpPackage.FromZip(packagePath,"AMD",default).GetAwaiter().GetResult(),"reject wrong GPU");
    var configPath=Path.Combine(temp,"larpcity.json");
    var pin=new LarpPackage("NVIDIA","v1.3.1","https://example.org/package.zip",localAsset.size,localAsset.digest![7..]);
    File.WriteAllText(configPath,System.Text.Json.JsonSerializer.Serialize(new[]{pin}));
    Check(LarpPackage.Read(configPath).Single().assets.Single() is {Pinned:true,Platform:"Windows-NVIDIA"},"read pinned download");
    File.WriteAllText(configPath,System.Text.Json.JsonSerializer.Serialize(new[]{pin with {Url="http://example.org/untrusted"}}));
    Reject(()=>LarpPackage.Read(configPath),"block insecure mirror");
    Check(LarpPackage.Bundled().Any(r=>r.assets.Any(a=>a.Pinned && a.Platform=="Windows-NVIDIA" && a.browser_download_url.StartsWith("https://"))),"unseal bundled package");
    Check(Library.IsVictoryZip(new Asset("victory-bogdy-v2.4.0-windows-x64-x86-64-v3.zip","",1,"sha256:test")),"match victory zip");
    var localTarget=ManagedRunners.Folder(temp,"NVIDIA");
    Task InstallLocal(Asset a)=>Library.Install(a,"v1.3.1",localTarget,temp,()=>{},new Progress<long>(),default,"NVIDIA","test");
    Reject(()=>InstallLocal(localAsset with {digest="sha256:"+new string('0',64)}).GetAwaiter().GetResult(),"reject incorrect SHA-256");
    await InstallLocal(localAsset);
    Check(ManagedRunners.Installed(temp,"NVIDIA") && File.Exists(packagePath),"install local ZIP without changing source");
    ManagedRunners.Remove(temp,"NVIDIA","");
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
    mods.Install(file,"1");
    File.Delete(active);
    mods.Remove(mods.List().Single());
    Check(mods.List().Count==0,"unregister missing mod");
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
    mods.Remove(Official(),confirmedBundle:true);
    Check(mods.BundleRemoved && !mods.List().Any(m=>m.BuiltIn) && !File.Exists(conflict),"confirmed bundle removal");
    mods.Install(zip,"2",trust,"test");
    Check(!mods.BundleRemoved && Official().Enabled,"manual bundle reinstall");
    var vodkaFolder = Directory.CreateDirectory(Path.Combine(temp, "vodka-mod-fixture")).FullName;
    File.WriteAllText(Path.Combine(vodkaFolder, "vodka.exe"), "");
    var vodkaTarget = new PortwatchRunner("vodka", "Vodka", Path.Combine(vodkaFolder, "vodka.exe"), Path.Combine(vodkaFolder, "mods"));
    var vodkaMods = new ModLibrary(vodkaFolder, () => { }, vodkaTarget);
    vodkaMods.Install(file, "1");
    Check(File.Exists(Path.Combine(vodkaFolder, "mods", "Test.dll")), "per-port mod target installs into the selected runner");
    var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
    var shippedZip = Path.Combine(repoRoot, "src", "AlaskaLauncher", "GeroMod6.zip");
    if (!File.Exists(shippedZip)) throw new Exception("shipped GeroMod6 bundle missing");
    var shipped = System.Text.Json.JsonSerializer.Deserialize<Bundle>(File.ReadAllText(shippedZip + ".json"))!;
    var shippedFolder = Path.Combine(temp, "gero-port");
    var shippedMods = new ModLibrary(shippedFolder, () => { });
    shippedMods.Install(shippedZip, shipped.Version, shipped, shipped.Build);
    var shippedPlugin = shippedMods.List().Single(x => x.BuiltIn);
    Check(File.Exists(Path.Combine(shippedFolder, "mods", "GeroMod6.asi")) &&
          File.Exists(Path.Combine(shippedFolder, "mods", "ViceHook.dll")) &&
          File.Exists(Path.Combine(shippedFolder, "mods", "GeroMod6Stuff", "banner.png")), "shipped GeroMod6 bundle installs three files");
    shippedMods.Toggle(shippedPlugin, shipped.Build);
    Check(!shippedMods.List().Single(x => x.BuiltIn).Enabled && !File.Exists(Path.Combine(shippedFolder, "mods", "GeroMod6.asi")),
        "shipped GeroMod6 can be disabled");
    shippedMods.Toggle(shippedMods.List().Single(x => x.BuiltIn), shipped.Build);
    Check(shippedMods.List().Single(x => x.BuiltIn).Enabled, "shipped GeroMod6 can be enabled");
    var registered = Directory.CreateDirectory(Path.Combine(temp, "registered-mod")).FullName;
    Directory.CreateDirectory(Path.Combine(registered, "mods", "extra"));
    File.WriteAllText(Path.Combine(registered, "mods", "first.txt"), "one");
    File.WriteAllText(Path.Combine(registered, "mods", "extra", "second.txt"), "two");
    var registeredMods = new ModLibrary(registered, () => { });
    registeredMods.Register("repo/test-mod", "v1", new[] { "first.txt", "extra/second.txt" });
    Check(registeredMods.List().Single().Files.Count == 2, "register existing mod files");
    File.WriteAllText(Path.Combine(registered, "mods", "first.txt"), "one-updated");
    registeredMods.Relink(registeredMods.List().Single(), "v2", new[] { "first.txt", "extra/second.txt" });
    Check(registeredMods.List().Single() is { Version: "v2", Enabled: true }, "relink updated mod hashes");
    registeredMods.Toggle(registeredMods.List().Single(), "");
    Check(!registeredMods.List().Single().Enabled, "toggle registered mod");
    registeredMods.Toggle(registeredMods.List().Single(), "");
    Check(File.Exists(Path.Combine(registered, "mods", "first.txt")), "re-enable registered mod");
    var coopRunner = Directory.CreateDirectory(Path.Combine(temp, "coop-runner")).FullName;
    File.WriteAllText(Path.Combine(coopRunner, "vodka.exe"), "");
    var coopStore = new ModLibrary(coopRunner, () => { },
        new PortwatchRunner("vodka", "Vodka", Path.Combine(coopRunner, "vodka.exe"), Path.Combine(coopRunner, "mods")));
    var coopZip = Path.Combine(temp, "coop-shape.zip");
    using (var z = ZipFile.Open(coopZip, ZipArchiveMode.Create))
        foreach (var name in CoopInstaller.Files) z.CreateEntry(name);
    Check(CoopInstaller.IsArchive(coopZip), "recognize 4PlayersCoop release");
    coopStore.Install(coopZip, "v2.0.0");
    Check(coopStore.List().Single() is { Id: "vyksav/4PlayersCoop", Enabled: true } coop &&
          coop.RootFiles?.Count == CoopInstaller.Files.Length && coop.Files.Count == 0, "install co-op host files beside Vodka");
    coopStore.CheckEnabledFiles(coopStore.List());
    coopStore.Toggle(coopStore.List().Single(), "");
    Check(!File.Exists(Path.Combine(coopRunner, "vodka-coop.exe")) &&
          File.Exists(Path.Combine(coopRunner, ".alaska-mods", "disabled-root", "vodka-coop.exe")), "toggle co-op host root files");
    coopStore.Toggle(coopStore.List().Single(), "");
    Check(File.Exists(Path.Combine(coopRunner, "vodka-coop.exe")), "re-enable co-op host");
    coopStore.Remove(coopStore.List().Single());
    Check(!File.Exists(Path.Combine(coopRunner, "vodka-coop.exe")) && File.Exists(Path.Combine(coopRunner, "vodka.exe")),
        "remove co-op host without touching Vodka");
    var menyooShape = Path.Combine(temp, "menyoo-shape.zip");
    using (var z = ZipFile.Open(menyooShape, ZipArchiveMode.Create))
        foreach (var name in new[] { "Menyoo-Pkg/scripts/install.ps1", "Menyoo-Pkg/bins/both/MenyooDX12.dll", "Menyoo-Pkg/Install-Menyoo.cmd" })
            z.CreateEntry(name);
    Check(MenyooInstaller.IsArchive(menyooShape), "recognize Menyoo release");
    Check(!MenyooInstaller.IsArchive(zip), "ignore ordinary mod package");
    var current = Version.Parse(ReleaseLine.Current);
    var next = new Version(current.Major, current.Minor, current.Build + 1);
    var otherLine = new Version(current.Major, current.Minor + 1, 0);
    string Manifest(string version, string url = "https://example.org/download",
        string sha = "0000000000000000000000000000000000000000000000000000000000000000") =>
        System.Text.Json.JsonSerializer.Serialize(new
        {
            schema = 2, channel = "stable", version,
            installer = new { url, size = 1L, sha256 = sha }
        });
    Check(LauncherUpdate.Parse(Manifest(next.ToString()), current)?.Version == next.ToString(), "new launcher update");
    Check(LauncherUpdate.Parse(Manifest(ReleaseLine.Current), current) == null, "no repeat update");
    Check(LauncherUpdate.Parse(Manifest(otherLine.ToString()), current)?.Version == otherLine.ToString(), "newer release line accepted");
    Reject(() => LauncherUpdate.Parse(Manifest(next.ToString(), "file:///C:/test.exe"), current), "reject local launch");
    Reject(() => LauncherUpdate.Parse(Manifest(next.ToString(), "http://example.org"), current), "reject insecure URL");
    Reject(() => LauncherUpdate.Parse(Manifest(next.ToString(), sha: "bad"), current), "reject invalid update hash");
    Check(ReleaseLine.Accepts(next) && !ReleaseLine.Accepts(otherLine) &&
        !ReleaseLine.Accepts(new Version(1,0,0)) && !ReleaseLine.Accepts(current), "only newer same-line");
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
