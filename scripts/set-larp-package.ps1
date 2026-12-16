# Record one verified FULL archive per GPU. Only the sealed URL, version, byte count and hash ship.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Zip,
    [Parameter(Mandatory)][uri]$Url,
    [Parameter(Mandatory)][version]$Version,
    [string]$Output = ''
)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
if ([string]::IsNullOrWhiteSpace($Output)) { $Output = Join-Path $PSScriptRoot '../src/AlaskaLauncher/larpcity.json' }
if (!$Url.IsAbsoluteUri -or $Url.Scheme -ne 'https' -or $Url.UserInfo -or $Url.Fragment) { throw 'Expected a direct HTTPS URL.' }
$resolvedUrl = $Url.AbsoluteUri
if ($resolvedUrl -match '^(https://[^/]+)/public/share/([A-Za-z0-9_-]+)$') {
    $resolvedUrl = "$($Matches[1])/public/api/resources/download?hash=$($Matches[2])"
}
function Seal-LarpUrl([string]$plainUrl) {
    $maskA = [byte[]](0x4B,0x91,0x2E,0xD7,0x18,0x63,0xA4,0x5C,0xE2,0x09,0x7F,0xB3,0x3D,0x86,0xC1,0x45)
    $maskB = [byte[]](0x2A,0xFE,0x41,0xB8,0x77,0x0C,0x9D,0x33,0x84,0x61,0x1E,0xC9,0x52,0xE7,0xA0,0x1B)
    $seed = New-Object byte[] 32
    for ($i = 0; $i -lt 16; $i++) {
        $seed[$i] = $maskA[$i] -bxor 0x5A
        $seed[$i + 16] = $maskB[$i] -bxor 0xA5
    }
    $rev = [byte[]]$seed.Clone(); [Array]::Reverse($rev)
    $sha = [Security.Cryptography.SHA256]::Create()
    try {
        $encKey = $sha.ComputeHash($seed)
        $macKey = $sha.ComputeHash($rev)
    } finally { $sha.Dispose() }
    $aes = [Security.Cryptography.Aes]::Create()
    try {
        $aes.Key = $encKey
        $aes.GenerateIV()
        $iv = $aes.IV
        $enc = $aes.CreateEncryptor()
        try {
            $plainBytes = [Text.Encoding]::UTF8.GetBytes($plainUrl)
            $cipher = $enc.TransformFinalBlock($plainBytes, 0, $plainBytes.Length)
        } finally { $enc.Dispose() }
    } finally { $aes.Dispose() }
    $signed = New-Object byte[] (16 + $cipher.Length)
    [Buffer]::BlockCopy($iv, 0, $signed, 0, 16)
    [Buffer]::BlockCopy($cipher, 0, $signed, 16, $cipher.Length)
    $hmac = [Security.Cryptography.HMACSHA256]::new($macKey)
    try { $mac = $hmac.ComputeHash($signed) } finally { $hmac.Dispose() }
    $blob = New-Object byte[] (16 + 32 + $cipher.Length)
    [Buffer]::BlockCopy($iv, 0, $blob, 0, 16)
    [Buffer]::BlockCopy($mac, 0, $blob, 16, 32)
    [Buffer]::BlockCopy($cipher, 0, $blob, 48, $cipher.Length)
    return 'v1:' + [Convert]::ToBase64String($blob)
}
$file=Get-Item -LiteralPath $Zip
$archive=[IO.Compression.ZipFile]::OpenRead($file.FullName)
try {
    $builds=@($archive.Entries | Where-Object { $_.Name -eq 'BUILD.txt' })
    if ($builds.Count -ne 1 -or $builds[0].Length -gt 65536) { throw 'Expected a single BUILD.txt.' }
    $exe=$builds[0].FullName -replace 'BUILD.txt$','bin/larp.exe'
    if (!$archive.GetEntry($exe).Length) { throw 'Expected a FULL package with bin/larp.exe.' }
    $reader=[IO.StreamReader]::new($builds[0].Open())
    try { $header=$reader.ReadLine() } finally { $reader.Dispose() }
    $keys=@('NVIDIA','AMD','ARC' | Where-Object { $header -match "\b$_\b" })
    if ($keys.Count -ne 1 -or $header -match '\bLinux\b') {throw 'Expected a Windows GPU build.'}
    if ($header -match '\bv?(\d+\.\d+\.\d+)\b' -and [version]$Matches[1] -ne $Version) {throw 'Version does not match BUILD.txt.'}
    $pin=[ordered]@{Platform=$keys[0];Version="v$Version";SealedUrl=(Seal-LarpUrl $resolvedUrl);Size=$file.Length;Sha256=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash}
} finally { $archive.Dispose() }
$packages=[System.Collections.Generic.List[object]]::new()
if (Test-Path -LiteralPath $Output) {
    $existing = Get-Content -LiteralPath $Output -Raw | ConvertFrom-Json
    foreach ($item in @($existing)) {
        if ($item.Platform -and $item.Platform -ne $pin.Platform) { $packages.Add($item) }
    }
}
$packages.Add($pin)
ConvertTo-Json -InputObject @($packages.ToArray()) | Set-Content -LiteralPath $Output -Encoding utf8
Get-Item -LiteralPath $Output | Select-Object FullName
