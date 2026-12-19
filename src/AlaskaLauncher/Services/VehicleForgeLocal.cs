using System.IO.Compression;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;

namespace AlaskaLauncher.Services;

/// <summary>
/// Keeps the bundled GeroMod6-VehicleForge-Local source projects in Vehicle Forge's
/// Projects folder. A new launcher build carries a new archive; its SHA-256 changes
/// and the installed copy is replaced. User files outside this folder are untouched.
/// </summary>
internal static class VehicleForgeLocal
{
    internal const string FolderName = "GeroMod6-VehicleForge-Local";
    internal const string PackageName = FolderName + ".zip";
    const string ReceiptName = ".alaska-vehicleforge.json";
    sealed record Receipt(string Sha256, string[] Files);

    internal static string InstallFolder(string localAppData) =>
        Path.Combine(localAppData, "VehicleForge", "Projects", FolderName);

    internal static readonly string[] BundledModels = ["patriot", "icedcreamvan"];

    internal static int SourceCount(string localAppData) => BundledModels.Count(id =>
        File.Exists(Path.Combine(InstallFolder(localAppData), id, id + ".vehicle")) &&
        File.Exists(Path.Combine(InstallFolder(localAppData), id, id + ".glb")));

    // The Forge-generated index advertises locally installed IDs. It is not a
    // guarantee that the current runner loaded their runtime packages.
    internal static int IndexedCount(string localAppData)
    {
        var index = Path.Combine(localAppData, "VehicleForge", "addons.tsv");
        var found = new HashSet<string>(StringComparer.Ordinal);
        try
        {
            foreach (var line in File.ReadLines(index))
            {
                var fields = line.Split('\t');
                if (fields.Length < 2) continue;
                var id = fields[0].StartsWith("gero_", StringComparison.Ordinal) ? fields[0][5..] : fields[0];
                var hash = fields[1];
                if (hash.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) hash = hash[2..];
                if (BundledModels.Contains(id, StringComparer.Ordinal) && hash.Length == 16 &&
                    ulong.TryParse(hash, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var key) && key > uint.MaxValue)
                    found.Add(id);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return found.Count;
    }

    internal static bool IsCurrent(string folder, string sha256)
    {
        try
        {
            var receipt = JsonSerializer.Deserialize<Receipt>(File.ReadAllText(Path.Combine(folder, ReceiptName)));
            return receipt != null && receipt.Sha256.Equals(sha256, StringComparison.OrdinalIgnoreCase) &&
                receipt.Files.All(file => File.Exists(Path.Combine(folder, file.Replace('/', Path.DirectorySeparatorChar))));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            return false;
        }
    }

    /// <summary>Install or update the projects. Returns true when a write happened.</summary>
    internal static bool Ensure(string localAppData, string packageFile)
    {
        if (!File.Exists(packageFile)) return false;
        string sha256;
        using (var input = File.OpenRead(packageFile)) sha256 = Convert.ToHexString(SHA256.HashData(input));
        var root = InstallFolder(localAppData);
        if (IsCurrent(root, sha256)) return false;

        var projects = Path.GetDirectoryName(root)!;
        Directory.CreateDirectory(projects);
        var staging = Path.Combine(projects, "." + FolderName + ".new-" + Guid.NewGuid().ToString("N"));
        var previous = Path.Combine(projects, "." + FolderName + ".old-" + Guid.NewGuid().ToString("N"));
        try
        {
            // The archive is bundled with the launcher. Check it anyway so a damaged
            // or replaced file cannot escape the project folder during extraction.
            using (var archive = ZipFile.OpenRead(packageFile))
            {
                if (archive.Entries.Count == 0) throw new InvalidDataException("The Vehicle Forge source archive is empty.");
                foreach (var entry in archive.Entries)
                {
                    var name = entry.FullName.Replace('\\', '/');
                    if (name.EndsWith('/')) continue;
                    if (Path.IsPathRooted(name) || name.Split('/').Any(part => part is "" or "." or ".."))
                        throw new InvalidDataException("The Vehicle Forge source archive contains an unsafe path.");
                }
            }
            ZipFile.ExtractToDirectory(packageFile, staging);
            var files = Directory.EnumerateFiles(staging, "*", SearchOption.AllDirectories)
                .Select(path => Path.GetRelativePath(staging, path).Replace('\\', '/')).OrderBy(name => name, StringComparer.Ordinal).ToArray();
            var receipt = new Receipt(sha256, files);
            File.WriteAllText(Path.Combine(staging, ReceiptName), JsonSerializer.Serialize(receipt));

            bool hadPrevious = Directory.Exists(root);
            if (hadPrevious) Directory.Move(root, previous);
            try { Directory.Move(staging, root); }
            catch
            {
                if (hadPrevious && !Directory.Exists(root)) Directory.Move(previous, root);
                throw;
            }
            if (hadPrevious)
            {
                try { Directory.Delete(previous, true); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
            return true;
        }
        finally
        {
            try { if (Directory.Exists(staging)) Directory.Delete(staging, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}
