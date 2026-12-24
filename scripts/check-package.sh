#!/usr/bin/env bash
# Fails unless the nupkg has the layout of the Neemle.LinqLite package.
set -euo pipefail
[ $# -eq 1 ] && [ -f "$1" ] || { echo "usage: $0 <nupkg>" >&2; exit 2; }
list=$(unzip -l "$1" | awk 'NR > 3 { print $4 }')
fail=0
need() {
  if ! printf '%s\n' "$list" | grep -Eq "$1"; then
    echo "missing: $2" >&2
    fail=1
  fi
}
need '^analyzers/dotnet/cs/Neemle\.LinqLite\.Generator\.dll$' 'generator assembly under analyzers/dotnet/cs'
need '^analyzers/dotnet/cs/Neemle\.LinqLite\.Emit\.dll$' 'Emit assembly under analyzers/dotnet/cs'
need '^analyzers/dotnet/cs/Neemle\.CSharpComposer\.dll$' 'Neemle.CSharpComposer.dll under analyzers/dotnet/cs'
props=$(printf '%s\n' "$list" | grep -Ec '^buildTransitive/[^/]+\.props$' || true)
[ "$props" -eq 1 ] || { echo "expected one props file under buildTransitive, found $props" >&2; fail=1; }
if printf '%s\n' "$list" | grep -q '^lib/'; then
  echo "unexpected entry under lib/" >&2
  fail=1
fi
if printf '%s\n' "$list" | grep -q '^ref/'; then
  echo "unexpected entry under ref/" >&2
  fail=1
fi
[ "$fail" -eq 0 ] && echo "package layout ok: $1"
exit "$fail"
