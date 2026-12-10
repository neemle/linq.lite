#!/usr/bin/env bash
# Counts the instructions per call of every demo scenario under cachegrind, generator off and on, JIT and static NativeAOT, prints the table and gates NativeAOT; usage: measure-instr.sh <channel>; env INSTR_CALLS.
set -euo pipefail
cd "$(dirname "$0")/.."
channel=${1:?usage: measure-instr.sh <channel>}
n=${INSTR_CALLS:-200000}
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
valgrind --version
cut -d: -f1 samples/Demo/expected.txt > "$work/names"
DEMO_OUT=$work/aot scripts/demo-aot.sh "$channel" both instr
scripts/consumer.sh samples/Demo Demo jit-off false "$work/jit-off"
scripts/consumer.sh samples/Demo Demo jit-on true "$work/jit-on"
count() {
  if [ "$1" = jit ]; then
    DOTNET_TieredCompilation=0 DOTNET_TieredPGO=0 scripts/count-instr.sh "$work/cg" dotnet "$work/jit-$2/bin/Demo.dll" --repeat "$3" "$4"
  else
    scripts/count-instr.sh "$work/cg" "$work/aot/$2/Demo" --repeat "$3" "$4"
  fi
}
while read -r name; do
  nets=
  for f in jit aot; do
    for m in off on; do
      base=$(count "$f" "$m" "$name" 0)
      total=$(count "$f" "$m" "$name" "$n")
      cat "$work/cg/stdout" >> "$work/out-$name"
      nets="$nets $((total - base))"
    done
  done
  [ "$(sort -u "$work/out-$name" | wc -l | tr -d ' ')" -eq 1 ] || { echo "$name: the four runs printed different results" >&2; cat "$work/out-$name" >&2; exit 1; }
  echo "$name $(cut -d' ' -f2 "$work/out-$name" | head -n 1)$nets"
done < "$work/names" > "$work/rows"
{
  echo "### $channel: instructions per call, cachegrind Ir, net of the N=0 run, N=$n calls"
  echo
  echo "Host CPU: $(lscpu | sed -n 's/^Model name: *//p'). Instrument: $(valgrind --version), --cache-sim=no, Ir from the I refs line. JIT untiered (DOTNET_TieredCompilation=0), informational. NativeAOT: the static musl binary of the scratch image on the host; the off build uses the size-optimised System.Linq. On versus off is compared only inside this run."
  echo
  echo "| scenario | gate | off JIT | on JIT | off NativeAOT | on NativeAOT | on/off NativeAOT |"
  echo "|---|---|---|---|---|---|---|"
  awk -v n="$n" '{ printf "| %s | %s | %.1f | %.1f | %.1f | %.1f | %.3f |\n", $1, $2, $3/n, $4/n, $5/n, $6/n, ($5 > 0 ? $6/$5 : 0) }' "$work/rows"
  awk '$2 != "info" && $4 > $3 { print "\nInformational, JIT on above off: " $1 }' "$work/rows"
} | tee -a "${GITHUB_STEP_SUMMARY:-/dev/null}"
awk '$2 != "info" && $6 > $5 { print "FAIL generator on executes more instructions than off in NativeAOT: " $0 }' "$work/rows" | tee "$work/fail" >&2
[ ! -s "$work/fail" ]
