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

    delegate void WinEventProc(nint hook, uint type, nint window, int obj, int child, uint thread, uint time);
    [DllImport("user32.dll")]
    static extern nint SetWinEventHook(uint first, uint last, nint module, WinEventProc callback, uint pid, uint thread, uint flags);
    [DllImport("user32.dll")]
    static extern bool UnhookWinEvent(nint hook);

    static bool RefreshWindow(nint window, uint pid)
    {
        GetWindowThreadProcessId(window, out var owner);
        if (owner != pid || !IsWindowVisible(window)) return false;
        int length = GetWindowTextLength(window);
        if (length <= 0) return false;
        var text = new System.Text.StringBuilder(length + 1);
        if (GetWindowText(window, text, text.Capacity) != length) return false;
        var title = text.ToString();
        var updated = Replace(title);
        if (updated != title)
        {
            GetWindowThreadProcessId(window, out owner);
            if (owner != pid) return false;
            SendMessageTimeout(window, 0x000C, 0, updated, 0x0002, 150, out _);
        }
        return updated.StartsWith("AlaskaLauncher", StringComparison.Ordinal);
    }

    static bool Refresh(uint pid)
    {
        bool ready = false;
        EnumWindows((window, _) =>
        {
            ready |= RefreshWindow(window, pid);
            return true;
        }, 0);
        return ready;
    }

    // Register and unhook on the dispatcher thread. Keep cross-process messages off it.
    internal static async Task Watch(Process process, Task exit, TaskCompletionSource ready)
    {
        const uint nameChanged = 0x800C;
        uint pid = (uint)process.Id;
        using var changed = new SemaphoreSlim(0, 1);
        nint pending = 0;
        WinEventProc callback = (_, _, window, obj, child, _, _) =>
        {
            if (obj != 0 || child != 0 || window == 0 || exit.IsCompleted) return;
            // Coalesce bursts. Always read the current stats instead of replaying old titles.
            if (Interlocked.Exchange(ref pending, window) == 0) changed.Release();
        };
        var hook = SetWinEventHook(nameChanged, nameChanged, 0, callback, pid, 0, 0);
        try
        {
            await Task.Run(async () =>
            {
                nint window = 0;
                while (!exit.IsCompleted && !process.HasExited)
                {
                    if (window == 0 ? Refresh(pid) : RefreshWindow(window, pid)) ready.TrySetResult();
                    // Scan at startup and as a fallback for windows without accessibility events.
                    window = await changed.WaitAsync(250).ConfigureAwait(false)
                        ? Interlocked.Exchange(ref pending, 0) : 0;
                }
            });
        }
        finally
        {
            if (hook != 0) UnhookWinEvent(hook);
            GC.KeepAlive(callback);
        }
    }
}
