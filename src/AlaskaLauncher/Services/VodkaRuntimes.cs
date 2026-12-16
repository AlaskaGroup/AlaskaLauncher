using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;

namespace AlaskaLauncher.Services;

// Pinned files copied from skuza-oss/vodka scripts/get-runtimes.ps1. The launcher verifies every
// file before it is placed beside vodka.exe, so the download server can never change a payload.
internal static class VodkaRuntimes
{
    internal sealed record RuntimeFile(string Path, string Source, string Sha256);
    internal sealed record Component(string Key, string Label, bool Required, string Folder,
        string? ArchiveUrl, string? ArchiveSha256, string? BaseUrl, RuntimeFile[] Files);

    const string D3d12 = "70489669C2BBEAF318B62D72B0AC3E753D521387BFC848C9763791C4E920BFCC";
    const string D3d12Core = "70A6D47D335B4A15180544C01A35B84474522A369DC582D85FE057313A3AEAA0";
    const string D3d12License = "C30B054818F141F016901BBB6260069BED3BDB0EE30BBAD52F389258EC1A50AF";
    const string D3d12LicenseCode = "903DF5512F7D02609FED0C780A9B704F5A3EEB6E4D84EBE42A29845C81899A3C";
    const string DlssBase = "https://github.com/NVIDIA/DLSS/raw/9981c6350dc58c0ce21f024fd65e31e851c31689";
    const string StreamlineArchive = "https://github.com/NVIDIA-RTX/Streamline/releases/download/v2.14.16/streamline-sdk-v2.14.16.zip";
    const string MfgArchive = "https://github.com/dashdogy/MFG-Unlocker/releases/download/v1.7.3/MFGUnlocker-v1.7.3.zip";
    const string FsrBase = "https://github.com/GPUOpen-LibrariesAndSDKs/FidelityFX-SDK/raw/7539ae8b6568ad29ed78a753404351daf3b5cca7/Kits/FidelityFX";
    const string XessArchive = "https://github.com/intel/xess/releases/download/v3.0.2/XeSS_SDK_3.0.2.zip";
    const string SdlArchive = "https://github.com/libsdl-org/SDL/releases/download/release-3.4.20/SDL3-3.4.20-win32-x64.zip";

    internal static readonly Component[] Components =
    [
        new("D3D12", "Microsoft Direct3D 12 Agility SDK 1.620.2", true, "D3D12",
            "https://api.nuget.org/v3-flatcontainer/microsoft.direct3d.d3d12/1.620.2/microsoft.direct3d.d3d12.1.620.2.nupkg", D3d12, null,
            [
                new("D3D12Core.dll", "build/native/bin/x64/D3D12Core.dll", D3d12Core),
                new("LICENSE.txt", "LICENSE.txt", D3d12License),
                new("LICENSE-CODE.txt", "LICENSE-CODE.txt", D3d12LicenseCode)
            ]),
        new("DLSS", "NVIDIA DLSS 310.9.16", false, "dlss", null, null, DlssBase,
            [
                new("nvngx_dlss.dll", "lib/Windows_x86_64/rel/nvngx_dlss.dll", "D00B5B0AB29C3CA101B70C3A5ECB3A01B7EF33766A3383A28A18623083E6123E"),
                new("LICENSE.txt", "LICENSE.txt", "D4216E39EBEF5F9B50A6712EBB37BEEB5379862A67733A9999C651F21592AAF0")
            ]),
        new("Streamline", "NVIDIA Streamline 2.14.16", false, "streamline", StreamlineArchive,
            "32041E51DB0CAB709A271B72A352281B690C2ABBD669A827809401A5DD23956B", null,
            [
                new("sl.interposer.dll", "bin/x64/sl.interposer.dll", "B1D7395AEBD7B9722841D64DCF7433680020B6A8E421F851C16D5BA0C2182EDF"),
                new("sl.common.dll", "bin/x64/sl.common.dll", "38EEA3B4209AFC455636EA372B5933D65FCC13BECEC6C84D101DCFC4D8648F75"),
                new("sl.dlss_g.dll", "bin/x64/sl.dlss_g.dll", "3ED9538DF724993BEA8A050195A6A78B9C8C8A566D5B05ADE477AAB3C390E90F"),
                new("sl.reflex.dll", "bin/x64/sl.reflex.dll", "443577E869352436FF7EC8F4D9C90418D3E95368436CE219261E0F4F07A38122"),
                new("sl.pcl.dll", "bin/x64/sl.pcl.dll", "5698C38E722318681F215C9FE68E45B9BEDD51378ACC699D8EEE26E961E57770"),
                new("nvngx_dlssg.dll", "bin/x64/nvngx_dlssg.dll", "8D59D49B36410DD6B62FEF2503A5871D347415BD85D943FA0848563A95DD50C7"),
                new("license.txt", "license.txt", "7B6F23E7D6F3AD6292F9308D2B42CDC3D82AE4E9B2ABB55F230279D83BEDD43D"),
                new("3rd-party-licenses.md", "3rd-party-licenses.md", "CB251639994465F31D2178C16ACEDF1FF4F9CEF1C370A09782ED36D4C86C1DCA"),
                new("nvngx_dlss.license.txt", "bin/x64/nvngx_dlss.license.txt", "3027F23CA5A46DD9CB8183FBD522983A86F64D7DAAC5982912BF9F214671F294"),
                new("reflex.license.txt", "bin/x64/reflex.license.txt", "EBF83C07FB3B2939908C3795D887AFDE3161C89A28BA391724EFC784CE1BDABE")
            ]),
        new("MFG", "Universal MFG-Unlocker 1.7.3", false, "mfg", MfgArchive,
            "004A22747FD00AA0EA906B5D9A6F2F7EF35578631B7F3849DA73CBA811CD1222", null,
            [
                new("MFGUnlocker.dll", "MFGUnlocker.dll", "AE31D1D40AD47C017E7A61C94B40EE828475EBC544BF4A84711C70B7FA46DB7C")
            ]),
        new("FSR", "AMD FidelityFX SDK 2.4.0", false, "fsr", null, null, FsrBase,
            [
                new("amd_fidelityfx_loader_dx12.dll", "signedbin/amd_fidelityfx_loader_dx12.dll", "E2191D3C0828BE45EB8AFFD4E3EC0378F2293ADC345B772A7170EDCF3B021ECB"),
                new("amd_fidelityfx_upscaler_dx12.dll", "signedbin/amd_fidelityfx_upscaler_dx12.dll", "AAD4FCCCCB29084A655F9A4F9F613BD22C8C03FB4A0F8840148CC6543B4CCACE"),
                new("amd_fidelityfx_framegeneration_dx12.dll", "signedbin/amd_fidelityfx_framegeneration_dx12.dll", "E6843252F58B0341A0D80F6A20BC0D840643EE95BC48C22CAC08745344577BB6"),
                new("LICENSE.md", "docs/license.md", "32357259B965D6A8001E9E508BA60EDA6034027C5923A7D226FFBAFF813C2BFB")
            ]),
        new("XeSS", "Intel XeSS SDK 3.0.2", false, "xess", XessArchive,
            "88B8A373F30E33F3558A77A93E634F11B8132FC3047EA1A8EDEEAD32B8471990", null,
            [
                new("libxess.dll", "bin/libxess.dll", "251659DD84A3E84DE67C886A4186E01F3ECA49B00641906FE38BB6B807E5D5B7"),
                new("libxess_fg.dll", "bin/libxess_fg.dll", "EC5E0C65E075570C6EDE72618BB666D0BE0C2E10B2EA9762C0FE8CB8E375AB27"),
                new("libxell.dll", "bin/libxell.dll", "D2030DCD694FDA8F2EC7E044B13E6DB8F0B56D4BA9113A5EFAD334E3F3DED8C7"),
                new("LICENSE.txt", "LICENSE.txt", "784BE42C39A4A4D03CF85D88E15E59D75828FCA773CE45B8DBFFFBD7EAF208DF")
            ]),
        new("SDL3", "SDL3 3.4.20", false, "", SdlArchive,
            "368BED8B24E44AD9EA372990814F2343FCFB9E468ABB7F8F4A3BC146C7304752", null,
            [
                new("SDL3.dll", "SDL3.dll", "66844F10251CC1C10619ED5D8E4E3224F564900EE6D69BA87D63DE782ADDAE40"),
                new("sdl3-license.txt", "LICENSE.txt", "1C040B8271B37E5076359F8FD54240E371114112924D2DF81EF87C7D6A1DFDFD")
            ])
    ];

    static bool IsTrustedUrl(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
        uri.Scheme == Uri.UriSchemeHttps && uri.UserInfo.Length == 0;

    static async Task<bool> MatchesAsync(string path, string expected, CancellationToken token)
    {
        if (!File.Exists(path)) return false;
        try
        {
            await using var stream = File.OpenRead(path);
            var hash = Convert.ToHexString(await SHA256.HashDataAsync(stream, token));
            return string.Equals(hash, expected, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    static async Task VerifyAsync(string path, string expected, string label, CancellationToken token)
    {
        await using var stream = File.OpenRead(path);
        var hash = Convert.ToHexString(await SHA256.HashDataAsync(stream, token));
        if (!string.Equals(hash, expected, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(label + " failed SHA-256 verification.");
    }

    static async Task DownloadAsync(HttpClient http, string url, string path, CancellationToken token)
    {
        if (!IsTrustedUrl(url)) throw new InvalidDataException("Insecure runtime URL.");
        using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, token);
        response.EnsureSuccessStatusCode();
        await using var input = await response.Content.ReadAsStreamAsync(token);
        await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 131072, true);
        await input.CopyToAsync(output, token);
    }

    static void MoveInto(string temp, string target)
    {
        var parent = Path.GetDirectoryName(target)!;
        RunnerPackage.RequireRealFolder(parent);
        Directory.CreateDirectory(parent);
        if (new FileInfo(target).LinkTarget != null) throw new IOException("Cannot replace a linked file: " + target);
        File.Move(temp, target, true);
    }

    internal static async Task InstallAsync(string folder, Action<string> report, CancellationToken token)
    {
        RunnerPackage.RequireRealFolder(folder);
        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("AlaskaLauncher/" + ReleaseLine.Current);
        var cache = Path.Combine(Path.GetTempPath(), "alaska-vodka-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(cache);
        try
        {
            for (int i = 0; i < Components.Length; i++)
            {
                token.ThrowIfCancellationRequested();
                var component = Components[i];
                report(component.Key + "   " + (i + 1) + "/" + Components.Length);
                var targetRoot = Path.Combine(folder, component.Folder);
                var missing = new List<RuntimeFile>();
                foreach (var file in component.Files)
                    if (!await MatchesAsync(Path.Combine(targetRoot, file.Path), file.Sha256, token)) missing.Add(file);
                if (missing.Count == 0) continue;

                string? archive = null;
                if (component.ArchiveUrl != null)
                {
                    if (!IsTrustedUrl(component.ArchiveUrl) || string.IsNullOrWhiteSpace(component.ArchiveSha256))
                        throw new InvalidDataException(component.Label);
                    archive = Path.Combine(cache, component.Key + "-" + Guid.NewGuid().ToString("N") + ".zip");
                    await DownloadAsync(http, component.ArchiveUrl, archive, token);
                    await VerifyAsync(archive, component.ArchiveSha256, component.Key + " archive", token);
                }
                else if (string.IsNullOrWhiteSpace(component.BaseUrl) || !IsTrustedUrl(component.BaseUrl))
                {
                    throw new InvalidDataException(component.Label);
                }

                var staged = new List<(string Temp, string Target)>();
                try
                {
                    if (archive != null)
                    {
                        using var zip = ZipFile.OpenRead(archive);
                        var buffer = new byte[81920];
                        foreach (var file in missing)
                        {
                            var entry = zip.Entries.FirstOrDefault(e =>
                                e.FullName.Replace('\\', '/').Equals(file.Source, StringComparison.OrdinalIgnoreCase))
                                ?? throw new InvalidDataException(component.Label + " · " + file.Source);
                            var temp = Path.Combine(cache, component.Key + "-" + Guid.NewGuid().ToString("N"));
                            VerifiedZip.Extract(entry, temp, buffer);
                            await VerifyAsync(temp, file.Sha256, file.Path, token);
                            staged.Add((temp, Path.Combine(targetRoot, file.Path)));
                        }
                    }
                    else
                    {
                        foreach (var file in missing)
                        {
                            var temp = Path.Combine(cache, component.Key + "-" + Guid.NewGuid().ToString("N"));
                            await DownloadAsync(http, component.BaseUrl!.TrimEnd('/') + "/" + file.Source, temp, token);
                            await VerifyAsync(temp, file.Sha256, file.Path, token);
                            staged.Add((temp, Path.Combine(targetRoot, file.Path)));
                        }
                    }
                    foreach (var item in staged)
                    {
                        token.ThrowIfCancellationRequested();
                        MoveInto(item.Temp, item.Target);
                    }
                }
                finally
                {
                    foreach (var item in staged)
                    {
                        try { if (File.Exists(item.Temp)) File.Delete(item.Temp); }
                        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                    }
                }
                if (archive != null)
                {
                    try { File.Delete(archive); }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                }
            }
        }
        finally
        {
            try { Directory.Delete(cache, true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }
}
