using System.IO;
using System.Net.Http;
using System.Text.Json;

namespace AlaskaLauncher.Services;

internal sealed record LauncherUpdate(string Version, string Url)
{
    static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = false })
        { Timeout = TimeSpan.FromSeconds(8), MaxResponseContentBufferSize = 65536 };

    static bool IsHttps(string? url) => Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps && uri.UserInfo.Length == 0;

    internal static LauncherUpdate? Parse(string json)
    {
        var item = JsonSerializer.Deserialize<LauncherUpdate>(json) ?? throw new JsonException();
        if (!System.Version.TryParse(item.Version, out var version) ||
            version is not { Major: 0, Minor: 1, Build: >= 0, Revision: -1 } ||
            version.ToString() != item.Version || !IsHttps(item.Url))
            throw new InvalidDataException();
        return ReleaseLine.Accepts(version) ? item : null;
    }

    internal static async Task<LauncherUpdate?> CheckAsync(string source)
    {
        if (!IsHttps(source)) throw new InvalidDataException();
        return Parse(await Http.GetStringAsync(source).ConfigureAwait(false));
    }
}
