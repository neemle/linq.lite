#!/bin/bash
# Fail if a copied upstream file listed in PROVENANCE.md no longer has its recorded sha256.
cd "$(dirname "$0")/.." || exit 1
sha() { if command -v sha256sum >/dev/null; then sha256sum "$1"; else shasum -a 256 "$1"; fi; }
bad=0
while IFS='`' read -r _ _ _ path _ sum _; do
  got=$(sha "$path" 2>/dev/null | cut -d' ' -f1)
  [ "$got" = "$sum" ] || { echo "changed or missing: $path"; bad=1; }
done < <(grep -E '^\| (runtime|dotnet/dotnet) \|' PROVENANCE.md)
exit $bad
