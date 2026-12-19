using System.IO.Compression;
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
