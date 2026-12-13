#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
mkdir -p artifacts
dest=$(mktemp -d "$PWD/artifacts/build-XXXXXXXX")
dotnet publish src/MelonLauncher -r win-x64 --self-contained true -c Release -o "$dest"
file "$dest/MelonLauncher.exe" | grep 'PE32+.*GUI.*x86-64'
cp LICENSE README.md docs/UPSTREAM_FEATURE_PARITY.md "$dest"
cd artifacts
version=$(dotnet msbuild ../src/MelonLauncher -getProperty:Version)
name=MelonLauncher-$version-win-x64.zip
(cd "$dest" && zip -q -r "$name.tmp.zip" . -x '*.pdb')
mv "$dest/$name.tmp.zip" "$name"
unzip -tq "$name"
sha256sum "$name" > "$name.sha256"
