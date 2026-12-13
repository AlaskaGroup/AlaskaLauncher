#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
for t in tests/*; do
  case "$t" in
    tests/LarpPhotos) dotnet build -c Release "$t" ;;
    *) dotnet run --configuration Release --project "$t" ;;
  esac
done
