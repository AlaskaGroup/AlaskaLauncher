using System.IO;

namespace AlaskaLauncher.Services;

// Copies a complete save tree to another port. The destination is backed up to
// the normal backup history before its folder is replaced, and the source stays.
internal static class SaveMigration
{
    internal static void Migrate(string source, string target, SaveBackupStore backups,
        string sourceLabel, string targetLabel, CancellationToken token = default)
    {
        var from = Path.GetFullPath(source).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var to = Path.GetFullPath(target).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var separator = Path.DirectorySeparatorChar;
        if (string.Equals(from, to, StringComparison.OrdinalIgnoreCase) ||
            to.StartsWith(from + separator, StringComparison.OrdinalIgnoreCase) ||
            from.StartsWith(to + separator, StringComparison.OrdinalIgnoreCase))
            throw new IOException("Source and target save folders overlap.");
        if (!Directory.Exists(from)) throw new IOException("No recognized slots.");
        if (!SaveScanner.Scan(from).HasSaves) throw new IOException("No recognized slots.");

        var title = Path.GetDirectoryName(to) ?? throw new IOException("Invalid save folder.");
        for (var parent = new DirectoryInfo(title); parent != null; parent = parent.Parent)
            if (parent.LinkTarget != null) throw new IOException("Linked save folder: " + parent.FullName);
        Directory.CreateDirectory(title);

        if (Directory.Exists(to))
        {
            var existing = SaveScanner.Scan(to);
            if (existing.HasSaves)
            {
                var backup = backups.Create(to, targetLabel, SaveScanner.ContentHash(to), existing,
                    manual: true, note: "Before migration from " + sourceLabel);
                if (backup.Outcome == SaveBackupStore.Outcome.AllLocked)
                    throw new IOException("Unlock a backup first.");
            }
        }

        var stage = to + ".migrate-" + Guid.NewGuid().ToString("N");
        var previous = to + ".previous-" + Guid.NewGuid().ToString("N");
        try
        {
            CopyTree(from, stage, token);
            token.ThrowIfCancellationRequested();
            if (!SaveScanner.Scan(stage).HasSaves) throw new InvalidDataException("No valid slots.");
            if (Directory.Exists(to)) Directory.Move(to, previous);
            try { Directory.Move(stage, to); }
            catch
            {
                if (Directory.Exists(previous) && !Directory.Exists(to)) Directory.Move(previous, to);
                throw;
            }
            if (Directory.Exists(previous))
            {
                try { Directory.Delete(previous, true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
        finally
        {
            if (Directory.Exists(stage))
            {
                try { Directory.Delete(stage, true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }

    static void CopyTree(string from, string to, CancellationToken token)
    {
        var root = new DirectoryInfo(from);
        if (root.LinkTarget != null) throw new IOException("Linked save folder: " + from);
        Directory.CreateDirectory(to);
        foreach (var item in root.EnumerateFileSystemInfos())
        {
            token.ThrowIfCancellationRequested();
            if (item.LinkTarget != null) throw new IOException("Linked save entry: " + item.FullName);
            var destination = Path.Combine(to, item.Name);
            if (item is DirectoryInfo folder)
            {
                CopyTree(folder.FullName, destination, token);
            }
            else if (item is FileInfo file)
            {
                File.Copy(file.FullName, destination, true);
                File.SetLastWriteTimeUtc(destination, file.LastWriteTimeUtc);
            }
        }
    }
}
