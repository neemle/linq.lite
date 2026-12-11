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
scripts/check-workflow.sh
rep() { printf '%7s' '' | tr ' ' "$1"; }
if git grep -nI -E "^($(rep '<')|$(rep '=')\$|$(rep '>'))"; then
  echo "committed merge conflict markers" >&2
  exit 1
fi
