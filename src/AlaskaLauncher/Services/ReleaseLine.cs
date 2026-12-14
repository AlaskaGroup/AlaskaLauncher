namespace AlaskaLauncher.Services;
internal static class ReleaseLine
{
    static readonly Version AssemblyVersion = typeof(ReleaseLine).Assembly.GetName().Version!;
    internal static readonly string Current = AssemblyVersion.ToString(3);
    internal static bool Accepts(Version v) =>
        v is { Major: 0, Minor: 1, Revision: -1 } && v.Build > AssemblyVersion.Build;
}
