#!/usr/bin/env bash
# Builds the oracle program as a static musl NativeAOT binary with the generator off or on, runs it and keeps its output, the log of the build and gen.txt (the whole output of the generator), and for the on mode the generated sources, in ORACLE_AOT_OUT; usage: oracle-aot.sh <channel> <mode>; the comparisons of the legs are made by the oracle-aot-gate command. Without a mode it still builds both modes and a JIT on binary and compares them as before (the proof head of LINQ-314 only).
set -euo pipefail
cd "$(dirname "$0")/.."
channel=${1:?usage: oracle-aot.sh <channel> [mode]}
mode=${2-}
work=${ORACLE_AOT_OUT:-$(mktemp -d)}
[ -n "${ORACLE_AOT_OUT-}" ] || trap 'rm -rf "$work"' EXIT
mkdir -p "$work"
gen=$(dotnet run --project tests/Oracle/Gen -c Release) || { printf '%s\n' "$gen" | grep -E '^(coverage|sampling)' >&2 || true; exit 1; }
printf '%s\n' "$gen" > "$work/gen.txt"
if [ -n "$mode" ]; then
  MSBUILD_EXTRA=-p:UseSizeOptimizedLinq=false AOT_PROJECT=tests/Oracle/Run AOT_BIN=Run AOT_EXPECT='' DEMO_OUT="$work" DEMO_GEN="$work" scripts/demo-aot.sh "$channel" "$mode" oracle-aot | tee "$work/aot.log"
  exit 0
fi
read -r _ _ _ _ records <<< "$(printf '%s\n' "$gen" | tail -n 1)"
scripts/consumer.sh tests/Oracle/Run Run jit true "$work/jit"
dotnet "$work/jit/bin/Run.dll" > "$work/jit.txt"
MSBUILD_EXTRA=-p:UseSizeOptimizedLinq=false AOT_PROJECT=tests/Oracle/Run AOT_BIN=Run AOT_EXPECT='' DEMO_OUT="$work/aot" scripts/demo-aot.sh "$channel" both oracle-aot | tee "$work/aot.log"
[ "$(grep -c 'IL2xxx_IL3xxx_warnings=0$' "$work/aot.log")" -eq 2 ] || { echo "the NativeAOT builds report IL2xxx or IL3xxx warnings" >&2; exit 1; }
differ() {
  local line
  line=$( { cmp "$1" "$2" || true; } | sed 's/.*line //')
  echo "$3: first differing record: $(sed -n "${line}p" "$1" | cut -f1)" >&2
  sed -n "${line}p" "$1" | sed "s/^/$4: /" >&2
  sed -n "${line}p" "$2" | sed "s/^/$5: /" >&2
  exit 1
}
for f in jit.txt aot/off/output.txt aot/on/output.txt; do
  [ -s "$work/$f" ] || { echo "$f: no output" >&2; exit 1; }
  [ "$(wc -l < "$work/$f" | tr -d ' ')" -eq "$records" ] || { echo "$f: records differ from the $records records printed by the generator" >&2; exit 1; }
done
cmp -s "$work/jit.txt" "$work/aot/on/output.txt" || differ "$work/jit.txt" "$work/aot/on/output.txt" "NativeAOT on differs from JIT on" "jit on" "aot on"
cmp -s "$work/aot/off/output.txt" "$work/aot/on/output.txt" || differ "$work/aot/off/output.txt" "$work/aot/on/output.txt" "NativeAOT on differs from NativeAOT off" "aot off" "aot on"
echo "oracle aot: $records records, NativeAOT on identical to JIT on and to NativeAOT off"
