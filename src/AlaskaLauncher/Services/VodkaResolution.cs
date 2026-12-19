using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;

namespace AlaskaLauncher.Services;

/// <summary>
/// VODKA applies its Resolution option at launch: LARP_RESOLUTION is the real input,
/// a resolution entry in settings.ini is ignored. Sizes outside VODKA's own list are
/// applied through its built-in VI-Ultrawide any-resolution patches.
/// </summary>
internal static class VodkaResolution
{
    // VODKA 0.7.6 settings choices accepted by LARP_RESOLUTION (output_choice).
    private static readonly HashSet<string> Listed = new(StringComparer.OrdinalIgnoreCase)
    {
        "3840x2400", "3840x2160", "3440x1440", "2560x1600", "2560x1440", "1920x1200",
        "1920x1080", "1680x1050", "1664x936", "1280x800", "1280x720"
    };

    internal static bool IsListed(string value) => Listed.Contains(value.Trim());

    internal static bool TryParse(string? value, out int width, out int height)
    {
        width = height = 0;
        if (string.IsNullOrWhiteSpace(value)) return false;
        var parts = value.Trim().Split('x', 'X');
        return parts.Length == 2 &&
            int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out width) &&
            int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out height) &&
            width is >= 640 and <= 7680 && height is >= 360 and <= 4320;
    }

    /// <summary>Set the VODKA launch environment for the chosen output size.</summary>
    internal static void Apply(ProcessStartInfo start, string runner, string? resolution, Action<string>? warn = null)
    {
        start.Environment.Remove("LARP_RESOLUTION");
        start.Environment["LARP_ULTRAWIDE"] = "0";
        if (string.IsNullOrWhiteSpace(resolution) || resolution.Trim().Equals("default", StringComparison.OrdinalIgnoreCase)) return;
        var size = resolution.Trim().ToLowerInvariant();
        if (IsListed(size))
        {
            start.Environment["LARP_RESOLUTION"] = size;
            return;
        }
        if (!TryParse(size, out int width, out int height))
        {
            warn?.Invoke("Unsupported resolution: " + size);
            return;
        }
        WriteOptions(runner, width, height);
        start.Environment["LARP_ULTRAWIDE"] = "1";
    }

    /// <summary>Update only res_x/res_y in VODKA's ultrawide/uw-options.ini, keeping user options.</summary>
    internal static void WriteOptions(string runner, int width, int height)
    {
        if (width is < 640 or > 7680 || height is < 360 or > 4320)
            throw new ArgumentOutOfRangeException(nameof(width), "The resolution is outside VODKA's supported range.");
        var folder = Path.Combine(runner, "ultrawide");
        Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, "uw-options.ini");
        var text = File.Exists(file) ? File.ReadAllText(file) : "";
        var updated = SetFlat(SetFlat(text, "res_x", width.ToString(CultureInfo.InvariantCulture)),
            "res_y", height.ToString(CultureInfo.InvariantCulture));
        if (updated == text) return;
        var temp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temp, updated, new UTF8Encoding(false));
            File.Move(temp, file, overwrite: true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    private static string SetFlat(string text, string key, string value)
    {
        var newline = text.Contains("\r\n") ? "\r\n" : "\n";
        var lines = text.Replace("\r\n", "\n").Split('\n').ToList();
        bool replaced = false;
        for (int i = 0; i < lines.Count; ++i)
        {
            var line = lines[i];
            int cut = line.Length;
            foreach (var marker in new[] { "//", ";", "#" })
            {
                int found = line.IndexOf(marker, StringComparison.Ordinal);
                if (found >= 0 && found < cut) cut = found;
            }
            var code = line[..cut];
            int equals = code.IndexOf('=');
            if (equals < 0 || !code[..equals].Trim().Equals(key, StringComparison.OrdinalIgnoreCase)) continue;
            var suffix = cut < line.Length ? " " + line[cut..].Trim() : "";
            lines[i] = key + " = " + value + suffix;
            replaced = true;
        }
        if (!replaced)
        {
            if (lines.Count > 0 && lines[^1].Length == 0) lines.Insert(lines.Count - 1, key + " = " + value);
            else lines.Add(key + " = " + value);
        }
        return string.Join(newline, lines);
    }
}
