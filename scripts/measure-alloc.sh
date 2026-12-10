#!/usr/bin/env bash
# Measures bytes per call of every demo scenario, generator off and on, in JIT and static NativeAOT, prints the table and gates it; usage: measure-alloc.sh <channel>.
set -euo pipefail
cd "$(dirname "$0")/.."
channel=${1:?usage: measure-alloc.sh <channel>}
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
cut -d: -f1 samples/Demo/expected.txt > "$work/names"
n=$(wc -l < "$work/names" | tr -d ' ')
scripts/demo-jit.sh --measure > "$work/jit.out" 2> "$work/jit.err" || { cat "$work/jit.err" >&2; exit 1; }
scripts/demo-aot.sh "$channel" both measure-alloc --measure > "$work/aot.out" 2> "$work/aot.err" || { cat "$work/aot.err" >&2; exit 1; }
for f in jit aot; do grep '^note ' "$work/$f.err" | tee -a "${GITHUB_STEP_SUMMARY:-/dev/null}" >&2 || true; grep -v '^note ' "$work/$f.err" > "$work/$f.lines" || true; done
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
  echo "### $channel: bytes per call (JIT untiered, static NativeAOT size-optimised)"
  echo
  echo "| scenario | gate | off JIT | on JIT | off NativeAOT | on NativeAOT |"
  echo "|---|---|---|---|---|---|"
  sed 's/ / | /g; s/^/| /; s/$/ |/' "$work/all"
  echo
  echo "NativeAOT binary bytes off/on: $(sed -n 's/.*bytes=\([0-9]*\) .*/\1/p' "$work/aot.out" | paste -s -d/ -)"
} | tee -a "${GITHUB_STEP_SUMMARY:-/dev/null}"
awk '$2 == "zero" && ($4 > 0 || $6 > 0) { print "FAIL zero-allocation scenario allocates: " $0 }
     $2 == "nomore" && ($4 > $3 || $6 > $5) { print "FAIL more bytes with the generator on than off: " $0 }' "$work/all" > "$work/fail"
cat "$work/fail" >&2
[ ! -s "$work/fail" ]
