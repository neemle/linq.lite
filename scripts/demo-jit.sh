#!/usr/bin/env bash
# Builds samples/Demo from the packed Neemle.LinqLite with the generator off and on, runs both in JIT and compares them with expected.txt.
set -euo pipefail
cd "$(dirname "$0")/.."
pkg=$(find artifacts -maxdepth 1 -name 'Neemle.LinqLite.*.nupkg' 2>/dev/null || true)
[ "$(printf '%s\n' "$pkg" | grep -c .)" -eq 1 ] || { echo "expected one Neemle.LinqLite nupkg in artifacts" >&2; exit 2; }
version=$(basename "$pkg" .nupkg)
version=${version#Neemle.LinqLite.}
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
export NUGET_PACKAGES=$work/packages
demo() {
  local name=$1 enabled=$2 out=$work/$1 count
  mkdir -p "$out"
  dotnet build samples/Demo -c Release -warnaserror --artifacts-path "$out/art" -o "$out/bin" -p:LinqLitePackageVersion="$version" \
    -p:LinqLiteEnabled="$enabled" -p:EmitCompilerGeneratedFiles=true -p:CompilerGeneratedFilesOutputPath="$out/gen" > "$out/build.log" 2>&1 || { cat "$out/build.log" >&2; return 1; }
  if grep -Eq 'CS8032|AD0001' "$out/build.log"; then echo "$name: generator did not load" >&2; return 1; fi
  count=$( { find "$out/gen" -name '*.cs' 2>/dev/null || true; } | wc -l | tr -d " ")
  if [ "$enabled" = true ]; then
    [ "$count" -gt 0 ] || { echo "$name: no generated sources" >&2; return 1; }
  else
    [ "$count" -eq 0 ] || { echo "$name: generated sources with the generator off" >&2; return 1; }
  fi
  [ -f "$out/bin/Demo.dll" ] || { echo "$name: Demo.dll missing" >&2; return 1; }
  [ -z "$(find "$out/bin" \( -name 'Neemle.CSharpComposer.dll' -o -name 'Emit.dll' -o -name 'Generator.dll' \))" ] || { echo "$name: build-time assembly in the output" >&2; return 1; }
  dotnet "$out/bin/Demo.dll" > "$out/output.txt"
  cmp "$out/output.txt" samples/Demo/expected.txt || { echo "$name: output differs from expected.txt" >&2; diff "$out/output.txt" samples/Demo/expected.txt >&2 || true; return 1; }
  echo "$name: $count generated sources, output equals expected.txt"
}
demo off false
demo on true
