using System.Diagnostics;
using System.IO.Compression;

namespace AlaskaLauncher.Services;

/// <summary>Runs the official Menyoo DX12 installer in its non-interactive mods mode.</summary>
internal static class MenyooInstaller
{
    internal const string Id = "joeplenty/menyoo-dx12";
    static readonly StringComparison Ignore = StringComparison.OrdinalIgnoreCase;

    internal static bool IsArchive(string package)
    {
        try
        {
            using var zip = ZipFile.OpenRead(package);
            bool script = false, proxy = false, installer = false;
            foreach (var entry in zip.Entries)
            {
                var name = entry.FullName.Replace('\\', '/');
                script |= name.EndsWith("/scripts/install.ps1", Ignore);
                proxy |= name.EndsWith("/bins/both/MenyooDX12.dll", Ignore);
                installer |= name.EndsWith("/Install-Menyoo.cmd", Ignore);
            }
            return script && proxy && installer;
        }
        catch (InvalidDataException) { return false; }
    }

    internal static void Install(string runner, ModLibrary store, string package, string version)
    {
        var temp = Directory.CreateDirectory(Path.Combine(runner, ".alaska-mods", "menyoo-setup-" + Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            ZipFile.ExtractToDirectory(package, temp);
            var script = Directory.EnumerateFiles(temp, "install.ps1", SearchOption.AllDirectories)
                .SingleOrDefault(p => Path.GetFileName(Path.GetDirectoryName(p)!).Equals("scripts", StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidDataException("Menyoo installer script is missing.");

            var start = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                WorkingDirectory = temp
            };
            foreach (var arg in new[]
                     {
                         "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", script,
                         "-GameDir", runner, "-Mode", "both", "-ProxyName", "mods", "-SkipBuild"
                     })
                start.ArgumentList.Add(arg);

            using var process = Process.Start(start) ?? throw new IOException("Menyoo setup could not start.");
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(300000))
            {
                try { process.Kill(true); } catch { }
                throw new IOException("Menyoo setup timed out.");
            }
            var text = output.GetAwaiter().GetResult();
            var errors = error.GetAwaiter().GetResult();
            if (process.ExitCode != 0)
            {
                var last = (errors + "\n" + text).Split('\n', StringSplitOptions.RemoveEmptyEntries)
                    .Select(line => line.Trim()).LastOrDefault(line => line.Length > 0);
                throw new IOException("Menyoo setup failed." + (string.IsNullOrEmpty(last) ? "" : " " + last));
            }

            var mods = Path.Combine(runner, "mods");
            var proxy = Path.Combine(mods, "MenyooDX12.dll");
            var stuff = Path.Combine(mods, "menyooStuff");
            if (!File.Exists(proxy) || !File.Exists(Path.Combine(stuff, ".menyoo_mods_installed")))
                throw new IOException("Menyoo setup did not create the expected files.");

            var files = new List<string> { "MenyooDX12.dll" };
            files.AddRange(Directory.EnumerateFiles(stuff, "*", SearchOption.AllDirectories)
                .Select(file => Path.GetRelativePath(mods, file).Replace('\\', '/')));
            var existing = store.List().FirstOrDefault(p => p.Id.Equals(Id, Ignore));
            if (existing is { Enabled: true }) store.Relink(existing, version, files);
            else
            {
                if (existing != null) store.Remove(existing);
                store.Register(Id, version, files);
            }

            // The launcher itself provides updating and removal, so these runner-root helpers are not needed.
            foreach (var name in new[] { "Update-Menyoo.cmd", "Uninstall-Menyoo.cmd" })
            {
                try
                {
                    var helper = Path.Combine(runner, name);
                    if (File.Exists(helper)) File.Delete(helper);
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
        finally
        {
            try { Directory.Delete(temp, true); } catch { }
        }
    }
}
