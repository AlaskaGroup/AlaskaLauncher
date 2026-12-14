using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace AlaskaLauncher.Services;

internal static class GameCaption
{
    // LarpCity periodically restores its original caption and appends live statistics.
    static readonly Regex Legacy = new(@"^\s*America(?:ns|s)(?:[\s_-]*Launcher)?(?=$|[^\p{L}\p{N}])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    internal static string Replace(string title) => Legacy.Replace(title, "AlaskaLauncher", 1);

    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(nint window, out uint pid);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern nint SendMessageTimeout(nint window, uint message, nuint wParam,
        string text, uint flags, uint milliseconds, out nuint result);

    delegate bool WindowVisitor(nint window, nint data);
    [DllImport("user32.dll")]
    static extern bool EnumWindows(WindowVisitor visitor, nint data);
    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(nint window);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetWindowText(nint window, System.Text.StringBuilder text, int length);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetWindowTextLength(nint window);

    internal static bool Refresh(Process process)
    {
        if (process.HasExited) return false;
        bool ready = false;
        // A console or a second window can be the process main window.
        EnumWindows((window, _) =>
        {
            GetWindowThreadProcessId(window, out var owner);
            if (owner != process.Id || !IsWindowVisible(window)) return true;
            int length = GetWindowTextLength(window);
            if (length <= 0) return true;
            var text = new System.Text.StringBuilder(length + 1);
            if (GetWindowText(window, text, text.Capacity) != length) return true;
            var title = text.ToString();
            var updated = Replace(title);
            if (updated != title)
            {
                GetWindowThreadProcessId(window, out owner);
                if (owner != process.Id) return true;
                SendMessageTimeout(window, 0x000C, 0, updated, 0x0002, 150, out var result);
            }
            if (updated.StartsWith("AlaskaLauncher", StringComparison.Ordinal)) ready = true;
            return true;
        }, 0);
        return ready;
    }

    internal static async Task Watch(Process process, Task exit, TaskCompletionSource ready)
    {
        while (!exit.IsCompleted)
        {
            try { if (Refresh(process)) ready.TrySetResult(); }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                if (exit.IsCompleted) return;
            }
            await Task.WhenAny(exit, Task.Delay(250));
        }
    }
}
