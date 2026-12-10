#!/usr/bin/env bash
# Builds samples/Demo from the packed Neemle.LinqLite with the generator off and on, runs both in JIT and compares them with expected.txt.
set -euo pipefail
cd "$(dirname "$0")/.."
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
demo() {
  scripts/consumer.sh samples/Demo Demo "$1" "$2" "$work/$1"
  dotnet "$work/$1/bin/Demo.dll" > "$work/$1/output.txt"
  cmp "$work/$1/output.txt" samples/Demo/expected.txt || { echo "$1: output differs from expected.txt" >&2; diff "$work/$1/output.txt" samples/Demo/expected.txt >&2 || true; exit 1; }
  echo "$1: output equals expected.txt"
}
demo off false
demo on true
