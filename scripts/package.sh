#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
case "$(uname -s)" in
  MINGW*|MSYS*|CYGWIN*) ;;
  *) echo 'Build the Windows Setup.exe and latest.json on Windows using installer/build-installer.ps1.' >&2; exit 1 ;;
esac
if command -v pwsh >/dev/null 2>&1; then
  exec pwsh -NoProfile -File installer/build-installer.ps1 "$@"
fi
exec powershell.exe -NoProfile -ExecutionPolicy Bypass -File installer/build-installer.ps1 "$@"
