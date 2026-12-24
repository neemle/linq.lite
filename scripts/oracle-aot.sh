#!/usr/bin/env bash
# Oracle as a NativeAOT binary: oracle-aot.sh <channel> <mode> <default|compact> [<i>/<n>], output in ORACLE_AOT_OUT.
# default passes no property, so the package decides; compact passes -p:UseSizeOptimizedLinq=true.
set -euo pipefail
cd "$(dirname "$0")/.."
usage='usage: oracle-aot.sh <channel> <mode> <default|compact> [<i>/<n>]'
channel=${1:?$usage}
mode=${2:?$usage}
case ${3:?$usage} in
  default) extra= ;;
  compact) extra=-p:UseSizeOptimizedLinq=true ;;
  *) echo "$usage" >&2; exit 2 ;;
esac
work=${ORACLE_AOT_OUT:-$(mktemp -d)}
[ -n "${ORACLE_AOT_OUT-}" ] || trap 'rm -rf "$work"' EXIT
mkdir -p "$work"
gen=$(dotnet run --project tests/Oracle/Gen -c Release -- ${4:+--shard "$4"}) ||
  { printf '%s\n' "$gen" | grep -E '^(coverage|sampling)' >&2 || true; exit 1; }
printf '%s\n' "$gen" > "$work/gen.txt"
MSBUILD_EXTRA=$extra AOT_PROJECT=tests/Oracle/Run AOT_BIN=Run AOT_EXPECT='' \
  DEMO_OUT="$work" DEMO_GEN="$work" scripts/demo-aot.sh "$channel" "$mode" oracle-aot | tee "$work/aot.log"
