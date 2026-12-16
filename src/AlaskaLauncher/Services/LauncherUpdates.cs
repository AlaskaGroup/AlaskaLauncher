using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace AlaskaLauncher.Services;

internal sealed class LauncherUpdateFile
{
    public string Url { get; set; } = "";
    public long Size { get; set; }
    public string Sha256 { get; set; } = "";
}

internal sealed class LauncherUpdate
{
    internal const string DefaultFeedUrl = "https://github.com/AlaskaGroup/AlaskaLauncher/releases/latest/download/latest.json";
    internal const int CurrentSchema = 2;

    static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    static readonly HttpClient CheckHttp = CreateHttp(TimeSpan.FromSeconds(12));
    internal static readonly HttpClient DownloadHttp = CreateHttp(TimeSpan.FromMinutes(30));

    static HttpClient CreateHttp(TimeSpan timeout)
    {
        var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = true, MaxAutomaticRedirections = 5 })
        {
            Timeout = timeout
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("AlaskaLauncher/" + ReleaseLine.Current);
        return client;
    }

    public int Schema { get; set; }
    public string Channel { get; set; } = "stable";
    public string Version { get; set; } = "";
    public string? NotesUrl { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }
    public LauncherUpdateFile? Installer { get; set; }
    public LauncherUpdateFile? Portable { get; set; }

    internal Version Number => System.Version.Parse(Version);
    internal LauncherUpdateFile InstallerFile => Installer ?? throw new InvalidDataException("Missing installer.");

    internal static bool IsHttps(string? url) => Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps && uri.UserInfo.Length == 0;

    static void ValidateFile(LauncherUpdateFile? file)
    {
        if (file == null || !IsHttps(file.Url) || file.Size <= 0 ||
            file.Sha256.Length != 64 || !file.Sha256.All(Uri.IsHexDigit))
            throw new InvalidDataException("Invalid update file.");
    }

    internal static LauncherUpdate? Parse(string json, Version current)
    {
        var item = JsonSerializer.Deserialize<LauncherUpdate>(json, Json) ?? throw new JsonException();
        if (item.Schema != CurrentSchema) throw new InvalidDataException("Unexpected update feed schema.");
        if (!string.IsNullOrWhiteSpace(item.Channel) && !item.Channel.Equals("stable", StringComparison.OrdinalIgnoreCase))
            return null;
        if (!System.Version.TryParse(item.Version, out var number) ||
            number.Major < 0 || number.Minor < 0 || number.Build < 0 || number.Revision != -1 ||
            number.ToString() != item.Version)
            throw new InvalidDataException("Unexpected update version.");
        ValidateFile(item.Installer);
        if (item.Portable != null) ValidateFile(item.Portable);
        if (item.NotesUrl != null && !IsHttps(item.NotesUrl)) throw new InvalidDataException("Invalid notes URL.");
        return number > current ? item : null;
    }

    internal static async Task<LauncherUpdate?> CheckAsync(string source, Version current, CancellationToken token = default)
    {
        if (!IsHttps(source)) throw new InvalidDataException("Invalid update source.");
        using var response = await CheckHttp.GetAsync(source, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        if (!IsHttps(response.RequestMessage?.RequestUri?.AbsoluteUri)) throw new InvalidDataException("Insecure update source.");
        await using var stream = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
        return Parse(await ReadLimitedAsync(stream, 256 * 1024, token).ConfigureAwait(false), current);
    }

    static async Task<string> ReadLimitedAsync(Stream stream, int limit, CancellationToken token)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, true, 4096, leaveOpen: false);
        var buffer = new char[4096];
        var text = new StringBuilder();
        int read;
        while ((read = await reader.ReadAsync(buffer.AsMemory(0, buffer.Length), token).ConfigureAwait(false)) > 0)
        {
            if (text.Length + read > limit) throw new InvalidDataException("Update feed is too large.");
            text.Append(buffer, 0, read);
        }
        return text.ToString();
    }
}
