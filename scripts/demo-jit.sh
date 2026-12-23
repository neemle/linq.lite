#!/usr/bin/env bash
# Builds samples/Demo from the packed Neemle.LinqLite with the generator off and on, runs both in JIT and compares
# them with expected.txt, then checks the interception report of both builds with demo-report.sh; run arguments go
# to the demo and a run with arguments is untiered and runs with concurrent GC off (measure; with it on, a
# background collection voids the allocation contexts of the threads without correcting the allocated-bytes
# counter, so the counter of the measuring thread can jump with no allocation: see The measurement in
# docs/required-checks.md). Producer form: DEMO_OUT (absolute dir) keeps the two build folders <mode>/bin, <mode>/gen
# and so on, for demo-pack. Consumer form: DEMO_BIN (a dir that holds <mode>/bin of a verified demo-jit artifact) builds
# nothing and checks no report, it only runs the given binaries. DEMO_ERR (absolute dir) keeps the standard error of
# each demo run in its own file jit-<mode>.err, for gcmode-check, and names the run that fails.
set -euo pipefail
cd "$(dirname "$0")/.."
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
base=${DEMO_BIN:-${DEMO_OUT:-$work}}
launch() {
  local name=$1; shift
  if [ $# -gt 0 ]; then
    DOTNET_TieredPGO=0 DOTNET_TieredCompilation=0 DOTNET_gcConcurrent=0 \
      dotnet "$base/$name/bin/Demo.dll" "$@" > "$work/$name.txt"
  else
    dotnet "$base/$name/bin/Demo.dll" > "$work/$name.txt"
  fi
}
demo() {
  local name=$1 enabled=$2; shift 2
  [ -n "${DEMO_BIN-}" ] ||
    scripts/consumer.sh samples/Demo Demo "$name" "$enabled" "$base/$name" -p:ErrorLog="$base/$name/report.sarif"
  if [ -n "${DEMO_ERR-}" ]; then
    launch "$name" "$@" 2> "$DEMO_ERR/jit-$name.err" ||
      { echo "JIT, generator $name: the demo run failed" >&2; exit 1; }
  else
    launch "$name" "$@"
  fi
  cmp "$work/$name.txt" samples/Demo/expected.txt ||
    { echo "$name: output differs from expected.txt" >&2
      diff "$work/$name.txt" samples/Demo/expected.txt >&2 || true; exit 1; }
  echo "$name: output equals expected.txt"
}
demo off false "$@"
demo on true "$@"
[ -n "${DEMO_BIN-}" ] || scripts/demo-report.sh "$base/on/report.sarif" "$base/off/report.sarif"
