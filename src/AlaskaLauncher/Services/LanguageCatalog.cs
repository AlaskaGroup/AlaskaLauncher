using System.Text.Json;
using System.IO;
namespace AlaskaLauncher.Services;

internal sealed class LanguageCatalog
{
    string? loaded;
    Dictionary<string, string> entries = new();
    public string Translate(string language, string key)
    {
        if (language is not ("hu" or "de" or "en")) language = "en";
        if (loaded != language)
        {
            var name = $"lang/{language}.json";
            using var embedded = typeof(LanguageCatalog).Assembly.GetManifestResourceStream(name);
            entries = embedded == null ? new() : JsonSerializer.Deserialize<Dictionary<string, string>>(embedded) ?? new();
            try
            {
                var file = Path.Combine(AppContext.BaseDirectory, name);
                if (File.Exists(file) && JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(file)) is { } custom)
                    foreach (var (id, text) in custom)
                        if (!string.IsNullOrWhiteSpace(text)) entries[id] = text;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { }
            loaded = language;
        }
        return entries.GetValueOrDefault(key, key);
    }
}
