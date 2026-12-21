#!/usr/bin/env bash
# Measures bytes per call of every demo scenario, generator off and on, in JIT and static NativeAOT, prints the table
# and gates it; usage: measure-alloc.sh <channel>. Each demo reads one strict window per scenario (the worst single
# call) with concurrent GC off (JIT: DOTNET_gcConcurrent=0 in scripts/demo-jit.sh; NativeAOT: MSBUILD_EXTRA below);
# the stage fails when a demo does not print that effective mode, and when the varying-capture info scenario, which
# always allocates, reports no allocation in any of the four runs.
set -euo pipefail
cd "$(dirname "$0")/.."
channel=${1:?usage: measure-alloc.sh <channel>}
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
cut -d: -f1 samples/Demo/expected.txt > "$work/names"
n=$(wc -l < "$work/names" | tr -d ' ')
intended='gcmode concurrent=False server=False'
scripts/demo-jit.sh --measure > "$work/jit.out" 2> "$work/jit.err" || { cat "$work/jit.err" >&2; exit 1; }
MSBUILD_EXTRA=-p:ConcurrentGarbageCollection=false scripts/demo-aot.sh "$channel" both measure-alloc --measure \
  > "$work/aot.out" 2> "$work/aot.err" || { cat "$work/aot.err" >&2; exit 1; }
for f in jit aot; do
  grep -E '^(gcmode|context) ' "$work/$f.err" | sed "s/^/$f: /" >> "$work/context" || true
  grep -Ev '^(gcmode|context) ' "$work/$f.err" > "$work/$f.lines" || true
  modes=$(grep '^gcmode ' "$work/$f.err" | paste -s -d'|' -)
  [ "$modes" = "$intended|$intended" ] || {
    echo "$f: expected the effective GC mode '$intended' once per demo run (off, on), got: $modes" >&2
    exit 1
  }
done
split() {
  [ "$(wc -l < "$work/$1.lines" | tr -d ' ')" -eq $((2 * n)) ] || { echo "$1: expected $((2 * n)) measure lines" >&2; exit 1; }
  head -n "$n" "$work/$1.lines" > "$work/$1-off"
  tail -n "$n" "$work/$1.lines" > "$work/$1-on"
  for m in off on; do cut -d' ' -f1 "$work/$1-$m" | cmp - "$work/names" || { echo "$1 $m: scenarios differ from expected.txt" >&2; exit 1; }; done
}
split jit
split aot
col() { cut -d' ' -f"$2" "$work/$1"; }
paste -d' ' "$work/names" <(col jit-on 3) <(col jit-off 2) <(col jit-on 2) <(col aot-off 2) <(col aot-on 2) > "$work/all"
{
  echo "### $channel: bytes per call (JIT untiered, static NativeAOT size-optimised, concurrent GC off)"
  echo
  echo "| scenario | gate | off JIT | on JIT | off NativeAOT | on NativeAOT |"
  echo "|---|---|---|---|---|---|"
  sed 's/ / | /g; s/^/| /; s/$/ |/' "$work/all"
  echo
  echo "NativeAOT binary bytes off/on: $(sed -n 's/.*bytes=\([0-9]*\) .*/\1/p' "$work/aot.out" | paste -s -d/ -)"
  echo
  echo "<details><summary>GC mode of each run, and a context line (counters only) for each scenario" \
    "whose worst call allocated</summary>"
  echo
  echo '```'
  cat "$work/context"
  echo '```'
  echo
  echo "</details>"
} | tee -a "${GITHUB_STEP_SUMMARY:-/dev/null}"
awk '$2 == "zero" && ($4 > 0 || $6 > 0) { print "FAIL zero-allocation scenario allocates: " $0 }
     $2 == "nomore" && ($4 > $3 || $6 > $5) { print "FAIL more bytes with the generator on than off: " $0 }
     $1 == "varying-capture-where-select-sum" {
       seen = 1
       if ($3 <= 0 || $4 <= 0 || $5 <= 0 || $6 <= 0)
         print "FAIL positive control: the varying-capture scenario reported no allocation in a run: " $0
     }
     END {
       if (!seen) print "FAIL positive control: the varying-capture scenario was not measured"
     }' "$work/all" > "$work/fail"
cat "$work/fail" >&2
[ ! -s "$work/fail" ]
