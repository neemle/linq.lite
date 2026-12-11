#!/usr/bin/env bash
# Builds a consumer project of the packed Neemle.LinqLite with the generator off or on and checks the build: usage consumer.sh <project> <assembly> <name> <true|false> <out> [dotnet build arguments].
set -euo pipefail
cd "$(dirname "$0")/.."
project=$1 assembly=$2 name=$3 enabled=$4 out=$5; shift 5
case $out in /*) ;; *) echo "$name: the output path must be absolute, got $out" >&2; exit 2 ;; esac
tag=$(sed -n 's:.*<VersionPrefix>\(.*\)</VersionPrefix>.*:\1:p' src/Package/Package.csproj)
suffix=$(sed -n 's:.*<VersionSuffix>\(.*\)</VersionSuffix>.*:\1:p' src/Package/Package.csproj)
wanted=artifacts/Neemle.LinqLite.$tag${suffix:+-$suffix}.nupkg
[ "$(find artifacts -maxdepth 1 -name '*.nupkg' 2>/dev/null)" = "$wanted" ] || { echo "$name: artifacts must hold exactly one nupkg, $wanted" >&2; exit 2; }
[ -z "$(ls -A "$out" 2>/dev/null)" ] || { echo "$name: the output folder $out exists and is not empty, use a fresh folder" >&2; exit 2; }
mkdir -p "$out"
export NUGET_PACKAGES=$out/packages
dotnet build "$project" -c Release -warnaserror --artifacts-path "$out/art" -o "$out/bin" -p:LinqLitePackageVersion="$(scripts/demo-version.sh)" \
  "$@" -p:LinqLiteEnabled="$enabled" -p:EmitCompilerGeneratedFiles=true -p:CompilerGeneratedFilesOutputPath="$out/gen" > "$out/build.log" 2>&1 || { cat "$out/build.log" >&2; exit 1; }
if grep -Eq 'CS8032|AD0001' "$out/build.log"; then echo "$name: generator did not load" >&2; exit 1; fi
count=$( { find "$out/gen" -name '*.cs' 2>/dev/null || true; } | wc -l | tr -d " ")
[ "$enabled" = true ] || [ "$count" -eq 0 ] || { echo "$name: generated sources with the generator off" >&2; exit 1; }
[ -f "$out/bin/$assembly.dll" ] || { echo "$name: $assembly.dll missing" >&2; exit 1; }
[ -z "$(find "$out/bin" \( -name 'Neemle.CSharpComposer.dll' -o -name 'Emit.dll' -o -name 'Generator.dll' \))" ] || { echo "$name: build-time assembly in the output" >&2; exit 1; }
echo "$name: $count generated sources"
