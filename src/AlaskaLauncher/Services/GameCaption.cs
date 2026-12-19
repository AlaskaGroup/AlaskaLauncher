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
    [DllImport("user32.dll")]
    static extern nint GetAncestor(nint window, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetWindowText(nint window, System.Text.StringBuilder text, int length);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetWindowTextLength(nint window);

    delegate void WinEventProc(nint hook, uint type, nint window, int obj, int child, uint thread, uint time);
    [DllImport("user32.dll")]
    static extern nint SetWinEventHook(uint first, uint last, nint module, WinEventProc callback, uint pid, uint thread, uint flags);
    [DllImport("user32.dll")]
    static extern bool UnhookWinEvent(nint hook);

    [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW")]
    static extern nint IconMessage(nint hwnd, uint message, nuint kind, nint icon,
        uint flags, uint timeout, out nuint result);
    [DllImport("user32.dll")]
    static extern nint CreateIconFromResourceEx(byte[] data, uint length, bool icon,
        uint version, int width, int height, uint flags);
    [DllImport("user32.dll")]
    static extern int GetSystemMetrics(int index);

    // WM_SETICON retains the handles. Share one pair for the launcher lifetime.
    static readonly Lazy<nint[]> GameIcons = new(() =>
    {
        try
        {
#if WINDOWS
            var bytes = WindowIconBytes();
            nint Decode(int size) => CreateIconFromResourceEx(bytes, (uint)bytes.Length, true,
                0x30000, size, size, 0);
            return [Decode(GetSystemMetrics(49)), Decode(GetSystemMetrics(11))];
#else
            return [];
#endif
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or FormatException or NotSupportedException or ArgumentException)
        {
            return [];
        }
    });

#if WINDOWS
    // GameIcon.png is a genuine RGBA cutout of the VI logo (transparent outside the outline).
    internal static byte[] WindowIconBytes() =>
        File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "GameIcon.png"));
#endif

    static void RefreshIcons(nint window)
    {
        var icons = GameIcons.Value;
        for (int i = 0; i < icons.Length; i++)
        {
            if (icons[i] == 0 || IconMessage(window, 0x7F, (nuint)i, 0, 2, 50, out var current) == 0) continue;
            if ((nint)current != icons[i])
                IconMessage(window, 0x80, (nuint)i, icons[i], 2, 50, out _);
        }
    }

    static bool RefreshWindow(nint window, uint pid)
    {
        GetWindowThreadProcessId(window, out var owner);
        if (owner != pid || GetAncestor(window, 2) != window) return false;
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
            if (SendMessageTimeout(window, 0x000C, 0, updated, 0x0002, 150, out _) == 0) return false;
        }
        if (!updated.StartsWith("AlaskaLauncher", StringComparison.Ordinal)) return false;
        RefreshIcons(window);
        return IsWindowVisible(window);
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
        const uint created = 0x8000, shown = 0x8002, nameChanged = 0x800C;
        uint pid = (uint)process.Id;
        using var changed = new SemaphoreSlim(0, 1);
        var pending = new System.Collections.Concurrent.ConcurrentDictionary<nint, byte>();
        WinEventProc callback = (_, kind, window, obj, child, _, _) =>
        {
            if (kind is not (created or shown or nameChanged) || obj != 0 || child != 0 || window == 0 || exit.IsCompleted) return;
            if (pending.TryAdd(window, 0) && changed.CurrentCount == 0) changed.Release();
        };
        var hook = SetWinEventHook(nameChanged, nameChanged, 0, callback, pid, 0, 0);
        var creationHook = SetWinEventHook(created, shown, 0, callback, pid, 0, 0);
        try
        {
            await Task.Run(async () =>
            {
                var elapsed = Stopwatch.StartNew();
                if (Refresh(pid)) ready.TrySetResult();
                while (!exit.IsCompleted && !process.HasExited)
                {
                    // Set the base caption before the runner caches it for the FPS counter.
                    int interval = !ready.Task.IsCompleted && elapsed.ElapsedMilliseconds < 15000 ? 16 : 250;
                    if (!await changed.WaitAsync(interval).ConfigureAwait(false) && Refresh(pid)) ready.TrySetResult();
                    foreach (var window in pending.Keys)
                        if (pending.TryRemove(window, out _) && RefreshWindow(window, pid)) ready.TrySetResult();
                }
            });
        }
        finally
        {
            if (hook != 0) UnhookWinEvent(hook);
            if (creationHook != 0) UnhookWinEvent(creationHook);
            GC.KeepAlive(callback);
        }
    }
}
