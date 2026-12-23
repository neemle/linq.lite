#!/usr/bin/env bash
# Builds the oracle program as a static musl NativeAOT binary with the generator off or on, runs it and keeps its output, the log of the build and gen.txt (the whole output of the generator), and for the on mode the generated sources, in ORACLE_AOT_OUT; usage: oracle-aot.sh <channel> <mode>; the comparisons of the legs are made by the oracle-aot-gate command.
set -euo pipefail
cd "$(dirname "$0")/.."
channel=${1:?usage: oracle-aot.sh <channel> <mode>}
mode=${2:?usage: oracle-aot.sh <channel> <mode>}
work=${ORACLE_AOT_OUT:-$(mktemp -d)}
[ -n "${ORACLE_AOT_OUT-}" ] || trap 'rm -rf "$work"' EXIT
mkdir -p "$work"
gen=$(dotnet run --project tests/Oracle/Gen -c Release) || { printf '%s\n' "$gen" | grep -E '^(coverage|sampling)' >&2 || true; exit 1; }
printf '%s\n' "$gen" > "$work/gen.txt"
MSBUILD_EXTRA=-p:UseSizeOptimizedLinq=false AOT_PROJECT=tests/Oracle/Run AOT_BIN=Run AOT_EXPECT='' DEMO_OUT="$work" DEMO_GEN="$work" scripts/demo-aot.sh "$channel" "$mode" oracle-aot | tee "$work/aot.log"
