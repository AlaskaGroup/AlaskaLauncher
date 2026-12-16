using System.IO;
using System.Net.Http;
using System.Security.Cryptography;

namespace AlaskaLauncher.Services;

internal static class LauncherUpdateDownloader
{
    internal static string TargetPath(string root, LauncherUpdate update) =>
        Path.Combine(root, "updates", update.Number.ToString(), "AlaskaLauncher-Setup.exe");

    internal static bool Matches(string path, LauncherUpdateFile file)
    {
        try
        {
            var info = new FileInfo(path);
            if (!info.Exists || info.Length != file.Size) return false;
            using var stream = info.OpenRead();
            return Convert.ToHexString(SHA256.HashData(stream)).Equals(file.Sha256, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    internal static async Task<string> DownloadAsync(LauncherUpdate update, string root,
        IProgress<int>? progress = null, CancellationToken token = default)
    {
        var installer = update.InstallerFile;
        var directory = Path.GetFullPath(Path.Combine(root, "updates", update.Number.ToString()));
        var target = Path.Combine(directory, "AlaskaLauncher-Setup.exe");
        if (Matches(target, installer))
        {
            progress?.Report(100);
            return target;
        }

        Directory.CreateDirectory(directory);
        var temporary = target + ".part";
        try
        {
            using var response = await LauncherUpdate.DownloadHttp
                .GetAsync(installer.Url, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            var final = response.RequestMessage?.RequestUri?.AbsoluteUri;
            if (!LauncherUpdate.IsHttps(final)) throw new InvalidDataException("Insecure update download.");
            if (response.Content.Headers.ContentLength is { } length && length != installer.Size)
                throw new InvalidDataException("Unexpected update size.");

            await using (var input = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false))
            await using (var output = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true))
            {
                var buffer = new byte[81920];
                long total = 0;
                var last = -1;
                int read;
                while ((read = await input.ReadAsync(buffer.AsMemory(0, buffer.Length), token).ConfigureAwait(false)) > 0)
                {
                    total += read;
                    if (total > installer.Size) throw new InvalidDataException("Unexpected update size.");
                    await output.WriteAsync(buffer.AsMemory(0, read), token).ConfigureAwait(false);
                    var percent = (int)Math.Clamp(total * 100 / installer.Size, 0, 99);
                    if (percent != last)
                    {
                        last = percent;
                        progress?.Report(percent);
                    }
                }
                await output.FlushAsync(token).ConfigureAwait(false);
                if (total != installer.Size) throw new InvalidDataException("Incomplete update download.");
            }

            if (!Matches(temporary, installer)) throw new InvalidDataException("Update SHA-256 mismatch.");
            File.Move(temporary, target, true);
            progress?.Report(100);
            return target;
        }
        catch
        {
            try { File.Delete(temporary); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            throw;
        }
    }
}
