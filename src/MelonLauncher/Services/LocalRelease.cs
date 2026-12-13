using System.Diagnostics;
using System.IO;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;

namespace MelonLauncher.Services;

// A SHA-256 pin supplied separately by the developer, never read from a downloaded ZIP.
internal record LocalRelease(string Version, string Sha256, string Notes)
{
    public System.Version Number => System.Version.Parse(Version);
    public string Stage(string package, string root, CancellationToken token)
    {
        if (Number <= new System.Version(0, 1, 0) || Number.Build < 0 || Number.Revision >= 0) throw new InvalidDataException(Version);
        using var stream = File.OpenRead(package);
        if (!Convert.ToHexString(SHA256.HashData(stream)).Equals(Sha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Release SHA-256 mismatch.");
        var target = Path.Combine(root, Number + "-" + Guid.NewGuid().ToString("N"));
        token.ThrowIfCancellationRequested();
        RunnerPackage.Install(package, target, "MelonLauncher.exe", _ => false, stage =>
        {
            token.ThrowIfCancellationRequested();
            using var image = File.OpenRead(Path.Combine(stage, "MelonLauncher.exe"));
            using var pe = new PEReader(image);
            if (pe.PEHeaders.CoffHeader.Machine != Machine.Amd64 || pe.PEHeaders.IsDll) throw new InvalidDataException("Windows x64 required.");
            var info = FileVersionInfo.GetVersionInfo(Path.Combine(stage, "MelonLauncher.dll"));
            if (new System.Version(info.FileMajorPart, info.FileMinorPart, info.FileBuildPart) != Number)
                throw new InvalidDataException("Unexpected launcher version.");
        });
        return Path.Combine(target, "MelonLauncher.exe");
    }
}
