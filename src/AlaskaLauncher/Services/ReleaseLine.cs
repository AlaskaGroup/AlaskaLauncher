namespace AlaskaLauncher.Services;
internal static class ReleaseLine
{
    static readonly Version AssemblyVersion = typeof(ReleaseLine).Assembly.GetName().Version!;
    internal static readonly string Current = AssemblyVersion.ToString(3);
    internal static bool SameLine(Version v) =>
        v.Major == AssemblyVersion.Major && v.Minor == AssemblyVersion.Minor;
    internal static bool Accepts(Version v) =>
        v.Revision == -1 && SameLine(v) && v.Build > AssemblyVersion.Build;
}
