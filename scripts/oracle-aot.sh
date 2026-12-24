#!/usr/bin/env bash
# Oracle as a NativeAOT binary, its output and gen.txt in ORACLE_AOT_OUT: oracle-aot.sh <channel> <mode> [<i>/<n>].
set -euo pipefail
cd "$(dirname "$0")/.."
channel=${1:?usage: oracle-aot.sh <channel> <mode> [<i>/<n>]}
mode=${2:?usage: oracle-aot.sh <channel> <mode> [<i>/<n>]}
work=${ORACLE_AOT_OUT:-$(mktemp -d)}
[ -n "${ORACLE_AOT_OUT-}" ] || trap 'rm -rf "$work"' EXIT
mkdir -p "$work"
gen=$(dotnet run --project tests/Oracle/Gen -c Release -- ${3:+--shard "$3"}) ||
  { printf '%s\n' "$gen" | grep -E '^(coverage|sampling)' >&2 || true; exit 1; }
printf '%s\n' "$gen" > "$work/gen.txt"
MSBUILD_EXTRA=-p:UseSizeOptimizedLinq=false AOT_PROJECT=tests/Oracle/Run AOT_BIN=Run AOT_EXPECT='' \
  DEMO_OUT="$work" DEMO_GEN="$work" scripts/demo-aot.sh "$channel" "$mode" oracle-aot | tee "$work/aot.log"
