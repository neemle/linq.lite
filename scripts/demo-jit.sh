#!/usr/bin/env bash
# Builds samples/Demo from the packed Neemle.LinqLite with the generator off and on, runs both in JIT and compares
# them with expected.txt, then checks the interception report of both builds with demo-report.sh; run arguments go
# to the demo and a run with arguments is untiered and runs with concurrent GC off (measure; with it on, a
# background collection voids the allocation contexts of the threads without correcting the allocated-bytes
# counter, so the counter of the measuring thread can jump with no allocation: see The measurement in
# docs/required-checks.md).
set -euo pipefail
cd "$(dirname "$0")/.."
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
demo() {
  local name=$1 enabled=$2; shift 2
  scripts/consumer.sh samples/Demo Demo "$name" "$enabled" "$work/$name" -p:ErrorLog="$work/$name/report.sarif"
  if [ $# -gt 0 ]; then
    DOTNET_TieredPGO=0 DOTNET_TieredCompilation=0 DOTNET_gcConcurrent=0 \
      dotnet "$work/$name/bin/Demo.dll" "$@" > "$work/$name/output.txt"
  else
    dotnet "$work/$name/bin/Demo.dll" > "$work/$name/output.txt"
  fi
  cmp "$work/$name/output.txt" samples/Demo/expected.txt || { echo "$name: output differs from expected.txt" >&2; diff "$work/$name/output.txt" samples/Demo/expected.txt >&2 || true; exit 1; }
  echo "$name: output equals expected.txt"
}
demo off false "$@"
demo on true "$@"
scripts/demo-report.sh "$work/on/report.sarif" "$work/off/report.sarif"
