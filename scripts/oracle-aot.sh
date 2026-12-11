#!/usr/bin/env bash
# Builds the oracle program as a static musl NativeAOT binary with the generator off and on, runs both, and fails unless the on output equals the JIT on output byte for byte and the on results (trace removed) equal the off results; usage: oracle-aot.sh <channel>; env ORACLE_AOT_OUT keeps the outputs in that folder.
set -euo pipefail
cd "$(dirname "$0")/.."
channel=${1:?usage: oracle-aot.sh <channel>}
work=${ORACLE_AOT_OUT:-$(mktemp -d)}
[ -n "${ORACLE_AOT_OUT-}" ] || trap 'rm -rf "$work"' EXIT
gen=$(dotnet run --project tests/Oracle/Gen -c Release) || { printf '%s\n' "$gen" | grep '^coverage' >&2 || true; exit 1; }
read -r _ _ _ _ records <<< "$(printf '%s\n' "$gen" | tail -n 1)"
scripts/consumer.sh tests/Oracle/Run Run jit true "$work/jit"
dotnet "$work/jit/bin/Run.dll" > "$work/jit.txt"
AOT_PROJECT=tests/Oracle/Run AOT_BIN=Run AOT_EXPECT='' DEMO_OUT="$work/aot" scripts/demo-aot.sh "$channel" both oracle-aot | tee "$work/aot.log"
awk -F'\t' -v OFS='\t' 'NR==100 { $2 = $2 "X" } 1' "$work/aot/on/output.txt" > "$work/t" && mv "$work/t" "$work/aot/on/output.txt"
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
  [ "$(wc -l < "$work/$f" | tr -d ' ')" -eq "$records" ] || { echo "$f: records differ from the $records chain methods printed by the generator" >&2; exit 1; }
done
cmp -s "$work/jit.txt" "$work/aot/on/output.txt" || differ "$work/jit.txt" "$work/aot/on/output.txt" "NativeAOT on differs from JIT on" "jit on" "aot on"
for m in off on; do awk -F'\t' -v OFS='\t' '{ print $1, $2 }' "$work/aot/$m/output.txt" > "$work/aot/$m/results.txt"; done
cmp -s "$work/aot/off/results.txt" "$work/aot/on/results.txt" || differ "$work/aot/off/results.txt" "$work/aot/on/results.txt" "NativeAOT on results differ from off results" "aot off" "aot on"
echo "oracle aot: $records records, NativeAOT on identical to JIT on, results equal to NativeAOT off"
