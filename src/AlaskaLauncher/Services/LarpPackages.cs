using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AlaskaLauncher.Services;

// The build supplies the expected digest independently of the download server.
internal sealed record LarpPackage(string Platform, string Version, string? Url, long Size, string Sha256, string? SealedUrl = null)
{
    static readonly byte[] KeyMaskA = [0x4B, 0x91, 0x2E, 0xD7, 0x18, 0x63, 0xA4, 0x5C, 0xE2, 0x09, 0x7F, 0xB3, 0x3D, 0x86, 0xC1, 0x45];
    static readonly byte[] KeyMaskB = [0x2A, 0xFE, 0x41, 0xB8, 0x77, 0x0C, 0x9D, 0x33, 0x84, 0x61, 0x1E, 0xC9, 0x52, 0xE7, 0xA0, 0x1B];

    static (byte[] encKey, byte[] macKey) DeriveKeys()
    {
        var seed = new byte[32];
        for (int i = 0; i < 16; i++)
        {
            seed[i] = (byte)(KeyMaskA[i] ^ 0x5A);
            seed[i + 16] = (byte)(KeyMaskB[i] ^ 0xA5);
        }
        return (SHA256.HashData(seed), SHA256.HashData(seed.Reverse().ToArray()));
    }

    internal static string Unseal(string sealedValue)
    {
        if (!sealedValue.StartsWith("v1:", StringComparison.Ordinal)) throw new InvalidDataException("LarpCity");
        var raw = Convert.FromBase64String(sealedValue[3..]);
        if (raw.Length <= 48) throw new InvalidDataException("LarpCity");
        var iv = raw.AsSpan(0, 16);
        var mac = raw.AsSpan(16, 32);
        var cipher = raw.AsSpan(48);
        var (encKey, macKey) = DeriveKeys();
        var signed = new byte[16 + cipher.Length];
        iv.CopyTo(signed);
        cipher.CopyTo(signed.AsSpan(16));
        if (!CryptographicOperations.FixedTimeEquals(HMACSHA256.HashData(macKey, signed), mac))
            throw new InvalidDataException("LarpCity");
        using var aes = Aes.Create();
        aes.Key = encKey;
        aes.IV = iv.ToArray();
        return System.Text.Encoding.UTF8.GetString(aes.DecryptCbc(cipher, iv));
    }

    internal static Release[] Bundled()
    {
        using var stream=typeof(LarpPackage).Assembly.GetManifestResourceStream("Data/larpcity.json");
        return stream==null ? [] : Read(stream);
    }
    internal static Release[] Read(string file)
    {
        if (!File.Exists(file)) return [];
        using var stream=File.OpenRead(file);
        return Read(stream);
    }
    static Release[] Read(Stream stream)
    {
        var pins=JsonSerializer.Deserialize<LarpPackage[]>(stream) ?? throw new InvalidDataException("LarpCity");
        return pins.Select(pin=>{
            var rawUrl = !string.IsNullOrWhiteSpace(pin.SealedUrl) ? Unseal(pin.SealedUrl) : pin.Url;
            if (!ManagedRunners.Keys.Contains(pin.Platform) ||
                !System.Version.TryParse(pin.Version?.TrimStart('v'),out _) ||
                pin.Size<=0 || !Regex.IsMatch(pin.Sha256 ?? "",@"\A[0-9a-fA-F]{64}\z") ||
                !Uri.TryCreate(rawUrl,UriKind.Absolute,out var address) ||
                address.Scheme!=Uri.UriSchemeHttps || address.UserInfo!="" || address.Fragment!="")
                throw new InvalidDataException("LarpCity");
            var asset=new Asset($"larp-{pin.Version}-windows-{pin.Platform}-FULL.zip",address.AbsoluteUri,
                pin.Size,"sha256:"+pin.Sha256){Pinned=true};
            return new Release(pin.Version,false,DateTime.UnixEpoch,null,[asset]);
        }).OrderByDescending(r=>System.Version.Parse(r.tag_name.TrimStart('v'))).ToArray();
    }

    internal static async Task<Release> FromZip(string path,string key,CancellationToken token)
    {
        if (!ManagedRunners.Keys.Contains(key)) throw new InvalidDataException(key);
        await using var input=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,131072,true);
        using var archive=new ZipArchive(input,ZipArchiveMode.Read,true);
        var builds=archive.Entries.Where(e=>e.Name.Equals("BUILD.txt",StringComparison.OrdinalIgnoreCase) &&
            e.Length is >0 and <=65536).ToList();
        if (builds.Count!=1 || !archive.Entries.Any(e=>e.FullName.Replace('\\','/').EndsWith("bin/larp.exe",StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException("LarpCity FULL ZIP · BUILD.txt / bin/larp.exe");
        using var reader=new StreamReader(builds[0].Open());
        var first=await reader.ReadLineAsync(token) ?? "";
        if (!Regex.IsMatch(first,@"\b"+key+@"\b",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant))
            throw new InvalidDataException("LarpCity · "+key+" / "+first);
        var match=Regex.Match(first+" "+Path.GetFileName(path),@"(?i)(?<!\d)v?(\d+\.\d+\.\d+(?:\.\d+)?)");
        var version=match.Success ? "v"+match.Groups[1].Value : "Local";
        input.Position=0;
        var hash=Convert.ToHexString(await SHA256.HashDataAsync(input,token));
        var asset=new Asset(Path.GetFileName(path),"",input.Length,"sha256:"+hash){LocalFile=path,LocalKey=key};
        return new Release(version,false,File.GetLastWriteTimeUtc(path),null,[asset]);
    }
}
