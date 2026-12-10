#!/usr/bin/env bash
# Builds the generated oracle program from the packed Neemle.LinqLite with the generator off and on, runs both in JIT and fails on any difference between the records.
set -euo pipefail
cd "$(dirname "$0")/.."
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
read -r chains interceptors <<< "$(dotnet run --project tests/Oracle/Gen -c Release | tail -n 1)"
[ "$chains" -gt 0 ] || { echo "the generator printed no chains" >&2; exit 1; }
oracle() {
  scripts/consumer.sh tests/Oracle/Run Run "$1" "$2" "$work/$1"
  dotnet "$work/$1/bin/Run.dll" > "$work/$1/output.txt"
  lines=$(wc -l < "$work/$1/output.txt" | tr -d ' ')
  echo "$1: $lines records for $chains chains"
  [ "$lines" -eq "$chains" ] || { echo "$1: records differ from the chains printed by the generator" >&2; exit 1; }
}
oracle off false
oracle on true
sources=$(find "$work/on/gen" -name '*.cs' | wc -l | tr -d ' ')
[ "$sources" -eq "$chains" ] || { echo "on: $sources generated sources for $chains chains" >&2; exit 1; }
calls=$(grep -rho "InterceptsLocation(" "$work/on/gen" | wc -l | tr -d ' ')
[ "$calls" -eq "$interceptors" ] || { echo "on: $calls interceptors for $interceptors expected by the table" >&2; exit 1; }
echo "on: $calls interceptors"
off=$work/off/output.txt on=$work/on/output.txt
if ! cmp -s "$off" "$on"; then
  line=$( { cmp "$off" "$on" || true; } | sed 's/.*line //')
  echo "first differing record: $(sed -n "${line}p" "$off" | cut -f1)" >&2
  sed -n "${line}p" "$off" | sed 's/^/off: /' >&2
  sed -n "${line}p" "$on" | sed 's/^/on:  /' >&2
  exit 1
fi
echo "oracle: off and on identical"
