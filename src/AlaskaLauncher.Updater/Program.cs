using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace AlaskaLauncher.Updater;

internal static class Program
{
    const string Caption = "AlaskaLauncher Updater";
    const uint MB_OK = 0x00000000;
    const uint MB_ICONERROR = 0x00000010;

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);

    [STAThread]
    static int Main(string[] args)
    {
        UpdaterOptions options;
        try
        {
            options = UpdaterOptions.Parse(args);
        }
        catch (Exception ex)
        {
            MessageBoxW(IntPtr.Zero, "Az AlaskaLauncher frissítője hibás paraméterekkel indult.\n\n" + ex.Message,
                Caption, MB_OK | MB_ICONERROR);
            return 2;
        }

        try
        {
            Log(options, "Updater started. Target " + options.TargetVersion + ", installer " + options.SetupPath);
            if (!File.Exists(options.SetupPath)) throw new FileNotFoundException("A letöltött telepítő nem található.", options.SetupPath);
            if (!HashMatches(options.SetupPath, options.Sha256))
                throw new InvalidDataException("A letöltött telepítő SHA-256 ellenőrzése sikertelen.");
            WaitForOldProcess(options);
            Thread.Sleep(400);
            var exitCode = RunInstaller(options);
            if (exitCode != 0) throw new IOException("A telepítő hibakóddal állt le: " + exitCode);
            if (!InstalledVersionMatches(options))
                throw new InvalidDataException("A telepítés után nem a várt verzió található.");
            Log(options, "Update installed successfully. Starting the new launcher.");
            if (options.Relaunch) StartLauncher(options);
            return 0;
        }
        catch (Exception ex)
        {
            Log(options, "FAILED: " + ex);
            MessageBoxW(IntPtr.Zero,
                "Az AlaskaLauncher frissítése nem sikerült.\n\n" + ex.Message + "\n\nA napló: " + options.LogPath,
                Caption, MB_OK | MB_ICONERROR);
            try { if (options.Relaunch) StartLauncher(options); }
            catch (Exception again) { Log(options, "Could not restart the launcher: " + again); }
            return 1;
        }
    }

    static void WaitForOldProcess(UpdaterOptions options)
    {
        try
        {
            using var old = Process.GetProcessById(options.ProcessId);
            if (!old.WaitForExit(60000))
                throw new TimeoutException("A régi launcher nem zárt be időben.");
            Log(options, "Old launcher exited.");
        }
        catch (ArgumentException)
        {
            Log(options, "Old launcher was already closed.");
        }
    }

    static bool HashMatches(string path, string expected)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).Equals(expected, StringComparison.OrdinalIgnoreCase);
    }

    static int RunInstaller(UpdaterOptions options)
    {
        // NSIS requires /D= to be last and unquoted, even when the path contains spaces.
        var info = new ProcessStartInfo(options.SetupPath)
        {
            UseShellExecute = true,
            Verb = "runas",
            WorkingDirectory = Path.GetDirectoryName(options.SetupPath)!,
            Arguments = "/S /D=" + options.InstallDir
        };
        using var process = Process.Start(info) ?? throw new InvalidOperationException("A telepítő nem indult el.");
        Log(options, "Installer started. PID " + process.Id);
        if (!process.WaitForExit(600000))
        {
            try { process.Kill(entireProcessTree: true); } catch (Exception) { }
            throw new TimeoutException("A telepítő nem fejeződött be időben.");
        }
        Log(options, "Installer exited with code " + process.ExitCode + ".");
        return process.ExitCode;
    }

    static bool InstalledVersionMatches(UpdaterOptions options)
    {
        var path = Path.Combine(options.InstallDir, "AlaskaLauncher.dll");
        if (!File.Exists(path)) return false;
        var info = FileVersionInfo.GetVersionInfo(path);
        return info.FileMajorPart == options.TargetVersion.Major &&
               info.FileMinorPart == options.TargetVersion.Minor &&
               info.FileBuildPart == options.TargetVersion.Build;
    }

    static void StartLauncher(UpdaterOptions options)
    {
        if (!File.Exists(options.LauncherPath))
            throw new FileNotFoundException("A launcher nem található.", options.LauncherPath);
        var info = new ProcessStartInfo(options.LauncherPath)
        {
            UseShellExecute = true,
            WorkingDirectory = options.InstallDir,
            Arguments = "--after " + Environment.ProcessId
        };
        Process.Start(info);
    }

    static void Log(UpdaterOptions options, string message)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(options.LogPath)!);
            File.AppendAllText(options.LogPath,
                "[" + DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + message + Environment.NewLine,
                Encoding.UTF8);
        }
        catch (Exception)
        {
            // A failed log write must not stop the update.
        }
    }
}
