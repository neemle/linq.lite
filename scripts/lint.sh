#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
for d in scripts .githooks; do
  [ -d "$d" ] || continue
  for f in "$d"/*; do
    bash -n "$f"
    shellcheck "$f"
  done
done
dotnet run --project tools/Neemle.LinqLite.Tools -c Release -- check-workflow
rep() { printf '%7s' '' | tr ' ' "$1"; }
if git grep -nI -E "^($(rep '<')|$(rep '=')\$|$(rep '>'))"; then
  echo "committed merge conflict markers" >&2
  exit 1
fi
if git grep -nIE -e '"[^"]*\.(Where|Select)\([^"]*\)\.[A-Z][A-Za-z]*\(' \
  -e '"[A-Za-z_][^"]*\.(Append|Prepend|Concat)\([^"]*\)\.[A-Z][A-Za-z]*\(' \
  -- . ':!tests/Integration' ':!tests/Allocation' ':!samples/Demo' ':!docs' ':!*.md'; then
  echo "chain literals outside the generated oracle source, tests/Integration, tests/Allocation and samples/Demo" >&2
  exit 1
fi
