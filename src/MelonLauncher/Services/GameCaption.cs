using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace MelonLauncher.Services;

internal static class GameCaption
{
    // LarpCity periodically restores its original caption and appends live statistics.
    static readonly Regex Legacy = new(@"^\s*America(?:ns|s)(?:[\s_-]*Launcher)?(?=$|[\s|:\-–—(\[])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    internal static string Replace(string title) => Legacy.Replace(title, "MelonLauncher", 1);

    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(nint window, out uint pid);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern nint SendMessageTimeout(nint window, uint message, nuint wParam,
        string text, uint flags, uint milliseconds, out nuint result);

    internal static void Refresh(Process process)
    {
        process.Refresh();
        var window = process.MainWindowHandle;
        if (window == 0) return;
        var title = process.MainWindowTitle;
        var updated = Replace(title);
        if (updated == title || process.HasExited) return;
        GetWindowThreadProcessId(window, out uint pid);
        if (pid != process.Id) return;
        // WM_SETTEXT, SMTO_ABORTIFHUNG. Never wait indefinitely for a compiling runner.
        SendMessageTimeout(window, 0x000C, 0, updated, 0x0002, 150, out _);
    }

    internal static async Task Watch(Process process, Task exit)
    {
        while (!exit.IsCompleted)
        {
            try { Refresh(process); }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                if (exit.IsCompleted) return;
            }
            await Task.WhenAny(exit, Task.Delay(250));
        }
    }
}
