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
