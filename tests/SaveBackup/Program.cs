// SPDX-License-Identifier: GPL-2.0-only
// Checks the save scanner and the 10-slot backup store against the sample saves in saves/ of the repository.
// Run: dotnet run --project tests/SaveBackup
using System.IO.Compression;
using AlaskaLauncher.Services;

static void Check(bool ok, string description)
{
    if (!ok) throw new InvalidOperationException("FAILED: " + description);
    Console.WriteLine("ok   " + description);
}

var work = Path.Combine(Path.GetTempPath(), "SaveBackupTest-" + Guid.NewGuid().ToString("N")[..8]);
Directory.CreateDirectory(work);

try
{
    var samples = Directory.CreateDirectory(Path.Combine(work, "fixtures")).FullName;
    foreach (var percent in new[]{ 1,20,50,70,100 })
    {
        var name = percent == 1 ? "Chapter 1 - Jason House.zip" : $"%{percent} Story.zip";
        using var archive = ZipFile.Open(Path.Combine(samples, name), ZipArchiveMode.Create);
        for (int i=10;i<=15;i++)
        {
            var bytes = new byte[296];
            BitConverter.GetBytes(new DateTimeOffset(2026,12,1,0,37,i+1,TimeSpan.Zero).ToUnixTimeSeconds()).CopyTo(bytes,16);
            BitConverter.GetBytes((uint)(uint.MaxValue * (percent/100d))).CopyTo(bytes,24);
            System.Text.Encoding.Unicode.GetBytes(i==15 ? "(Autosave) The End of the Road" : "Earlier").CopyTo(bytes,36);
            using var output = archive.CreateEntry($"saves/user/profile/SARC{i:D4}/v1/1").Open();
            output.Write(bytes);
        }
    }
    // Unpack a sample zip's saves/ folder the way a runner has it.
    string Unpack(string name)
    {
        var dir = Path.Combine(work, "src", Path.GetFileNameWithoutExtension(name));
        var tmp = dir + ".x";
        ZipFile.ExtractToDirectory(Path.Combine(samples, name), tmp);
        Directory.Move(Path.Combine(tmp, "saves"), dir);
        Directory.Delete(tmp, true);
        return dir;
    }
    void CopyDir(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(to, Path.GetRelativePath(from, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target, true);
        }
    }

    // ---- Scanner ----
    var s20 = SaveScanner.Scan(Unpack("%20 Story.zip"));
    var s50 = SaveScanner.Scan(Unpack("%50 Story.zip"));
    var s70 = SaveScanner.Scan(Unpack("%70 Story.zip"));
    var s100Dir = Unpack("%100 Story.zip");
    var s100 = SaveScanner.Scan(s100Dir);
    var ch1 = SaveScanner.Scan(Unpack("Chapter 1 - Jason House.zip"));

    Check(s100.HasSaves && s100.Slots.Count == 6, "%100 Story has 6 save slots");
    Check(s100.Title == "The End of the Road", "Title is the newest slot's mission, without (Autosave)");
    Check(SaveScanner.FormatProgress(s100.Progress) == "100%", "Finished story shows 100%");
    Check(s100.SavedAtUtc == new DateTime(2026, 12, 1, 0, 37, 16, DateTimeKind.Utc), "Save time comes from the header");
    Check(s100.Slots.Single(x => x.Container == "SARC0015").IsAutosave, "SARC0015 is the autosave");
    Check(ch1.Progress < s20.Progress && s20.Progress < s50.Progress && s50.Progress < s70.Progress && s70.Progress < s100.Progress,
        "Progress rises with the story: Chapter 1 < 20% < 50% < 70% < 100% saves");

    var emptyDir = Path.Combine(work, "src", "empty");
    Directory.CreateDirectory(emptyDir);
    Check(!SaveScanner.Scan(emptyDir).HasSaves, "An empty folder has no saves");

    var zipped = SaveScanner.ScanZip(Path.Combine(samples, "%100 Story.zip"));
    Check(zipped.Progress == s100.Progress && zipped.SavedAtUtc == s100.SavedAtUtc && zipped.Slots.Count == s100.Slots.Count, "Scanning the zip gives the same as the folder");

    // ---- Store ----
    var store = new SaveBackupStore(Path.Combine(work, "backups"));
    var hash100 = SaveScanner.ContentHash(s100Dir);
    var first = store.Create(s100Dir, "Darner", hash100, s100, manual: false);
    Check(first.Outcome == SaveBackupStore.Outcome.Created, "First backup is made");
    Check(SaveScanner.ZipContentHash(store.PathOf(first.Entry!)) == hash100, "Backup zip has the same content hash as the folder");
    Check(SaveScanner.ScanZip(store.PathOf(first.Entry!)).Progress == s100.Progress, "Backup zip reads back the same progress");
    Check(store.Create(s100Dir, "Darner", hash100, s100, manual: false).Outcome == SaveBackupStore.Outcome.Unchanged, "An unchanged save is not backed up twice");

    store.SetLocked(first.Entry!, true);
    // 11 more different saves: one file changed each time.
    var marker = Path.Combine(s100Dir, "marker.txt");
    for (int i = 0; i < 11; i++)
    {
        File.WriteAllText(marker, "change " + i);
        var r = store.Create(s100Dir, "Darner", SaveScanner.ContentHash(s100Dir), s100, manual: i % 2 == 0);
        Check(r.Outcome == SaveBackupStore.Outcome.Created, "Backup " + (i + 2) + " is made");
        Thread.Sleep(10);
    }
    var list = store.List();
    Check(list.Count == SaveBackupStore.SlotCount, "Never more than 10 backups");
    Check(list.Any(e => e.File == first.Entry!.File), "The locked oldest backup survived the rotation");
    Check(Directory.EnumerateFiles(store.Root, "backup-*.zip").Count() == SaveBackupStore.SlotCount, "Rotated zips are deleted from disk");

    foreach (var e in list) store.SetLocked(e, true);
    File.WriteAllText(marker, "all locked");
    Check(store.Create(s100Dir, "Darner", SaveScanner.ContentHash(s100Dir), s100, manual: false).Outcome == SaveBackupStore.Outcome.AllLocked,
        "No backup when all 10 slots are locked");

    var victim = store.List().Last();
    store.Delete(victim);
    Check(store.List().Count == 9 && !File.Exists(store.PathOf(victim)), "Delete removes the entry and its zip");

    File.Delete(Path.Combine(store.Root, "index.json"));
    var recovered = store.List();
    Check(recovered.Count == 9 && recovered.All(e => e.Locked && e.Source == "Recovered"), "A lost index is rebuilt from the zips, locked");
    Check(recovered.Any(e => e.Progress == s100.Progress && e.Title == "The End of the Road"), "Recovered backups keep progress and title");

    // ---- Port paths ----
    var local = Path.Combine(work, "local");
    Directory.CreateDirectory(local);
    var vodkaRunner = Path.Combine(work, "VodkaNoData");
    Directory.CreateDirectory(vodkaRunner);
    Check(PortPaths.Data("Vodka", vodkaRunner, local) == Path.Combine(local, "larp", "data"),
        "Vodka without a data folder beside the runner uses LOCALAPPDATA\\larp\\data");
    var vodkaPortable = Path.Combine(work, "VodkaPortable");
    Directory.CreateDirectory(Path.Combine(vodkaPortable, "data"));
    Check(PortPaths.Data("Vodka", vodkaPortable, local) == Path.Combine(vodkaPortable, "data"),
        "Vodka with a data folder beside the runner uses the portable folder");
    Check(PortPaths.Data("LarpCity", vodkaRunner, local) == Path.Combine(vodkaRunner, "data"),
        "LarpCity uses its runner data folder");
    Check(PortPaths.Saves(Path.Combine(vodkaRunner, "data")) ==
        Path.Combine(vodkaRunner, "data", PortPaths.TitleId, "saves"), "Saves live under the title id");

    // ---- Save migration ----
    var migrationSource = Path.Combine(work, "migration-source");
    CopyDir(s100Dir, migrationSource);
    var migrationTarget = Path.Combine(work, "migration-target");
    CopyDir(Path.Combine(work, "src", "%70 Story"), migrationTarget);
    var migrationStore = new SaveBackupStore(Path.Combine(work, "migration-backups"));
    SaveMigration.Migrate(migrationSource, migrationTarget, migrationStore, "LarpCity", "Vodka");
    var migrated = SaveScanner.Scan(migrationTarget);
    Check(migrated.Slots.Count == s100.Slots.Count && Math.Abs(migrated.Progress - s100.Progress) < 0.000001,
        "Migration copies all save slots");
    Check(SaveScanner.Scan(migrationSource).Progress == s100.Progress, "Migration leaves the source saves in place");
    var beforeMigration = migrationStore.List().Single();
    Check(beforeMigration.Source == "Vodka" && Math.Abs(beforeMigration.Progress - 0.7) < 0.01,
        "Migration backs up the target port's previous saves");
    Check(beforeMigration.Note == "Before migration from LarpCity", "Migration names the source in the backup note");
    Check(!Directory.EnumerateFileSystemEntries(work).Any(path =>
            Path.GetFileName(path).StartsWith("migration-target.", StringComparison.Ordinal)),
        "Migration leaves no temporary folders");
    static bool Rejected(Action action)
    {
        try { action(); return false; }
        catch (IOException) { return true; }
    }
    Check(Rejected(() => SaveMigration.Migrate(migrationTarget, migrationTarget, migrationStore, "Vodka", "LarpCity")),
        "Migration rejects the same folder as source and target");
    var emptySource = Path.Combine(work, "migration-empty");
    Directory.CreateDirectory(emptySource);
    Check(Rejected(() => SaveMigration.Migrate(emptySource, migrationTarget, migrationStore, "LarpCity", "Vodka")),
        "Migration rejects a source with no saves");
    Check(SaveScanner.Scan(migrationTarget).Progress == s100.Progress, "Rejected migrations leave the target untouched");

    Console.WriteLine("All save backup checks passed.");
}
finally
{
    try { Directory.Delete(work, true); } catch { }
}
