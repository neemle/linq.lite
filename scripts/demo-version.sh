#!/usr/bin/env bash
# Prints the version of the one Neemle.LinqLite nupkg in artifacts, read from its file name.
set -euo pipefail
cd "$(dirname "$0")/.."
pkg=$(find artifacts -maxdepth 1 -name 'Neemle.LinqLite.*.nupkg' 2>/dev/null || true)
[ "$(printf '%s\n' "$pkg" | grep -c .)" -eq 1 ] ||
  { echo "expected one Neemle.LinqLite nupkg in artifacts" >&2; exit 2; }
version=$(basename "$pkg" .nupkg)
echo "${version#Neemle.LinqLite.}"
