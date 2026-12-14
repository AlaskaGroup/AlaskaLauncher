using System.Diagnostics;
using System.Runtime.InteropServices;

namespace AlaskaLauncher.Launcher;

/// <summary>
/// Small bootstrapper that starts AlaskaLauncher.exe.
/// It looks for the launcher next to itself, one level up, or at the path recorded
/// by the installer, then hands over the command line and exits.
/// </summary>
internal static class Program
{
    const string MainExeName = "AlaskaLauncher.exe";
    const string Caption = "AlaskaLauncher";
    const string InstallKey = @"SOFTWARE\AlaskaLauncher";

    // Win32 message box, so the bootstrapper needs no UI framework and stays a few megabytes.
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);

    const uint MB_OK = 0x00000000;
    const uint MB_ICONERROR = 0x00000010;
    const uint MB_ICONWARNING = 0x00000030;

    [STAThread]
    static int Main(string[] args)
    {
        try
        {
            var wait = false;
            var forwarded = new List<string>();
            foreach (var arg in args)
            {
                if (arg.Equals("--wait", StringComparison.OrdinalIgnoreCase)) wait = true;
                else forwarded.Add(arg);
            }

            var exe = Locate();
            if (exe is null)
            {
                Tell($"{MainExeName} could not be found.\n\n" +
                     "Reinstall AlaskaLauncher, or start {MainExeName} directly from the folder you extracted it into.",
                     MB_ICONERROR);
                return 2;
            }

            var start = new ProcessStartInfo(exe)
            {
                UseShellExecute = false,
                WorkingDirectory = Path.GetDirectoryName(exe)!
            };
            foreach (var arg in forwarded) start.ArgumentList.Add(arg);

            using var process = Process.Start(start);
            if (process is null)
            {
                Tell($"{MainExeName} did not start.", MB_ICONERROR);
                return 3;
            }

            if (!wait) return 0;
            process.WaitForExit();
            return process.ExitCode;
        }
        catch (Exception error)
        {
            Tell(error.Message, MB_ICONERROR);
            return 1;
        }
    }

    /// <summary>Next to the bootstrapper, one folder up, or the installed location.</summary>
    static string? Locate()
    {
        var here = AppContext.BaseDirectory;
        foreach (var candidate in new[]
                 {
                     Path.Combine(here, MainExeName),
                     Path.Combine(Path.GetFullPath(Path.Combine(here, "..")), MainExeName)
                 })
        {
            if (File.Exists(candidate)) return candidate;
        }

        foreach (var hive in new[] { Microsoft.Win32.Registry.CurrentUser, Microsoft.Win32.Registry.LocalMachine })
        {
            try
            {
                using var key = hive.OpenSubKey(InstallKey);
                if (key?.GetValue("InstallDir") is not string dir) continue;
                var candidate = Path.Combine(dir, MainExeName);
                if (File.Exists(candidate)) return candidate;
            }
            catch (Exception) when (hive == Microsoft.Win32.Registry.LocalMachine)
            {
                // A missing or unreadable machine key is not fatal; the user hive may still work.
            }
        }

        return null;
    }

    static void Tell(string text, uint icon) => MessageBoxW(IntPtr.Zero, text, Caption, MB_OK | icon);
}
