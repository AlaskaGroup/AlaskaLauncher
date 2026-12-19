// SPDX-License-Identifier: GPL-2.0-only
using System.IO;
using System.Reflection.PortableExecutable;
using System.Diagnostics;
using System.Xml;

namespace AlaskaLauncher.Services;

/// <summary>Finds the game on the PC by its exe. It only reads file names and that exe's header.</summary>
internal static class GameFinder
{
    internal const string ExeName = "game_scarlett_master.exe";

    // Same PE identity and Xbox package fallback as Vodka's first_run.rs.
    internal static string? GameVersion(string exe)
    {
        try
        {
            using var file = new FileStream(exe, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var pe = new PEReader(file);
            if (pe.PEHeaders is not { PEHeader.Magic: PEMagic.PE32Plus, CoffHeader.Machine: Machine.Amd64 }) return null;
            if (pe.PEHeaders.CoffHeader.TimeDateStamp == 0x6AF783D4 && pe.PEHeaders.PEHeader.SizeOfImage == 0x0B06D000)
                return "1.0.2.1";

            var manifest = Path.Combine(Path.GetDirectoryName(exe)!, "MicrosoftGame.Config");
            if (File.Exists(manifest))
            {
                try
                {
                    using var xml = XmlReader.Create(manifest, new XmlReaderSettings {
                        DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 256 * 1024
                    });
                    while (xml.Read())
                        if (xml.NodeType == XmlNodeType.Element && xml.LocalName == "Identity" &&
                            Version.TryParse(xml.GetAttribute("Version"), out var identity) && identity.Revision >= 0)
                            return identity.ToString();
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or XmlException) { }
            }
            var info = FileVersionInfo.GetVersionInfo(exe);
            if (Version.TryParse(info.FileVersion?.Replace(", ", "."), out var version) && version.Revision >= 0)
                return version.ToString();
            var numeric = new Version(info.FileMajorPart, info.FileMinorPart, info.FileBuildPart, info.FilePrivatePart);
            return numeric == new Version(0,0,0,0) ? null : numeric.ToString();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or BadImageFormatException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    /// <summary>The game's exe in <paramref name="folder"/> or its game subfolder, or null.</summary>
    internal static string? ExeIn(string folder) =>
        new[] { Path.Combine(folder, ExeName), Path.Combine(folder, "game", ExeName) }.FirstOrDefault(IsGame);

    /// <summary>A 64-bit program of that name: a placeholder or a cut-off copy is not offered.</summary>
    private static bool IsGame(string exe)
    {
        try
        {
            if (!File.Exists(exe)) return false;
            using var file = new FileStream(exe, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var pe = new PEReader(file);   // headers only, however large the game is
            return pe.PEHeaders is { PEHeader.Magic: PEMagic.PE32Plus, CoffHeader.Machine: Machine.Amd64 };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or BadImageFormatException)
        {
            return false;
        }
    }

    /// <summary>Every copy of the game under <paramref name="roots"/>, the ones nearest the top first.</summary>
    internal static IReadOnlyList<string> Search(IEnumerable<string> roots, CancellationToken ct)
    {
        var found = new List<string>();
        // One level deeper than the runner search: game folders are often nested under a publisher or library folder.
        InstallFinder.Walk(roots, dir =>
        {
            var exe = Path.Combine(dir, ExeName);
            if (!IsGame(exe)) return false;
            found.Add(exe);
            return true;
        }, null, ct, maxDepth: 6);
        return found;
    }
}
