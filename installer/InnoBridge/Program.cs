using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace AlaskaLauncher.Setup;

internal static class Program
{
    static Stream Resource(string name) => Assembly.GetExecutingAssembly().GetManifestResourceStream(name)
        ?? throw new InvalidDataException("Missing installer payload: " + name);

    static string ExpectedHash()
    {
        using var reader = new StreamReader(Resource("Wizard.sha256"));
        var hash = reader.ReadToEnd().Trim();
        if (hash.Length != 64 || !hash.All(Uri.IsHexDigit)) throw new InvalidDataException("Invalid installer SHA-256.");
        return hash;
    }

    static void CheckHash(Stream input, string expected)
    {
        if (!Convert.ToHexString(SHA256.HashData(input)).Equals(expected, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Installer payload verification failed.");
    }

    // Older AlaskaLauncher updaters pass NSIS's unquoted, final /D= path.
    // Joining the remaining arguments preserves spaces in custom install paths.
    internal static string[] Translate(string[] args)
    {
        bool silent = false;
        string? path = null;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i].Equals("/S", StringComparison.OrdinalIgnoreCase)) silent = true;
            else if (args[i].StartsWith("/D=", StringComparison.OrdinalIgnoreCase))
            {
                path = string.Join(" ", args.Skip(i))[3..];
                if (!Path.IsPathFullyQualified(path) || path.Contains('"') || path.Contains('\r') || path.Contains('\n'))
                    throw new ArgumentException("Invalid installation path.");
                path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
                break;
            }
            else throw new ArgumentException("Unknown Setup argument: " + args[i]);
        }
        var translated = new List<string> { "/NORESTART" };
        if (silent)
        {
            translated.AddRange(["/VERYSILENT", "/SUPPRESSMSGBOXES", "/SP-", "/NOCANCEL", "/NORESTARTAPPLICATIONS"]);
            // Preserve the existing all-users Desktop shortcut on an update.
            var desktop = Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory);
            if (desktop.Length > 0 && File.Exists(Path.Combine(desktop, "AlaskaLauncher.lnk")))
                translated.Add("/TASKS=desktopicon");
        }
        if (path != null) translated.Add("/DIR=" + path);
        return translated.ToArray();
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int MessageBoxW(IntPtr window, string text, string caption, uint flags);

    [STAThread]
    static int Main(string[] args)
    {
        string? folder = null, wizard = null;
        bool verify = args.Length == 1 && args[0] == "--verify";
        bool silent = args.Any(a => a.Equals("/S", StringComparison.OrdinalIgnoreCase));
        try
        {
            string expected = ExpectedHash();
            if (verify)
            {
                using var input = Resource("Wizard.exe");
                CheckHash(input, expected);
                var test = Translate(["/S", @"/D=C:\Program", @"Files\AlaskaLauncher"]);
                if (!test.Contains("/VERYSILENT") || !test.Contains(@"/DIR=C:\Program Files\AlaskaLauncher"))
                    throw new InvalidDataException("Updater argument compatibility check failed.");
                return 0;
            }

            string[] translated = Translate(args);
            folder = Directory.CreateTempSubdirectory("AlaskaSetup-").FullName;
            wizard = Path.Combine(folder, "AlaskaLauncher-Wizard.exe");
            using (var input = Resource("Wizard.exe"))
            using (var output = new FileStream(wizard, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                input.CopyTo(output);

            // Validate the extracted installer while holding a read handle that
            // prevents overwriting or deleting it until the elevated wizard exits.
            using var locked = new FileStream(wizard, FileMode.Open, FileAccess.Read, FileShare.Read);
            CheckHash(locked, expected);
            var start = new ProcessStartInfo(wizard) { UseShellExecute = true, Verb = "runas", WorkingDirectory = folder };
            foreach (string arg in translated) start.ArgumentList.Add(arg);
            using var process = Process.Start(start) ?? throw new IOException("Windows Setup did not start.");
            process.WaitForExit();
            return process.ExitCode;
        }
        catch (Exception ex)
        {
            if (!silent && !verify) MessageBoxW(IntPtr.Zero, ex.Message, "AlaskaLauncher Setup", 0x10);
            return 1;
        }
        finally
        {
            try
            {
                if (wizard != null) File.Delete(wizard);
                if (folder != null) Directory.Delete(folder);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }
}
