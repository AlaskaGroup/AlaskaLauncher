using System.Runtime.Versioning;
using Microsoft.Win32;

namespace AlaskaLauncher.Services;

// Dedicated video memory reported by the display class registry keys. The value is
// available before the game runs, so recommendations do not depend on a previous log.
[SupportedOSPlatform("windows")]
internal static class GraphicsMemory
{
    const string DisplayClass = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";

    internal static int? DedicatedMiB(string? vendor = null)
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(DisplayClass);
            if (key == null) return null;
            int? best = null;
            foreach (var name in key.GetSubKeyNames())
            {
                if (!int.TryParse(name, out _)) continue;
                using var card = key.OpenSubKey(name);
                if (card == null) continue;
                var description = card.GetValue("DriverDesc") as string;
                if (vendor != null && (description == null ||
                    !description.Contains(vendor, StringComparison.OrdinalIgnoreCase))) continue;
                var raw = card.GetValue("HardwareInformation.qwMemorySize");
                long bytes = raw switch
                {
                    long value => value,
                    int value => (uint)value,
                    byte[] value when value.Length >= 8 => BitConverter.ToInt64(value, 0),
                    byte[] value when value.Length >= 4 => BitConverter.ToUInt32(value, 0),
                    _ => 0L
                };
                if (bytes <= 0) continue;
                var mib = (int)Math.Min(int.MaxValue, bytes / 1048576L);
                if (best == null || mib > best.Value) best = mib;
            }
            return best;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return null;
        }
    }

    internal static int? NvidiaMiB() => DedicatedMiB("NVIDIA");
}
