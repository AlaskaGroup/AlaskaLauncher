namespace AlaskaLauncher.Services;

internal static class GeroHotkey
{
    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern uint GetPrivateProfileInt(string section, string name, int fallback, string file);

    internal static string Read() => Name(GetPrivateProfileInt("Controls", "MenuKey", 123,
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeroMod6", "settings.ini")));

    internal static string Name(uint code) => code switch
    {
        115 or 121 => "F12",
        >= 112 and <= 135 => $"F{code-111}",
        >= 96 and <= 105 => $"NUM{code-96}",
        45 => "INSERT", 36 => "HOME", 35 => "END", 46 => "DELETE", 19 => "PAUSE",
        _ => "F12"
    };
}
