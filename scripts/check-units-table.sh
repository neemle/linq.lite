#!/usr/bin/env bash
# Compares the class names of the Where, Select and Iterator files of dotnet/runtime with the Reference class table of docs/units.md; usage: check-units-table.sh <branch>... ; env UPSTREAM_DIR (folder with one subfolder of .cs files per branch, nothing is fetched), UNITS_DOC, UPSTREAM_BASE.
set -euo pipefail
cd "$(dirname "$0")/.."
doc=${UNITS_DOC:-docs/units.md}
base=${UPSTREAM_BASE:-https://raw.githubusercontent.com/dotnet/runtime}
path=src/libraries/System.Linq/src/System/Linq
files="Where.cs Where.SpeedOpt.cs Where.SizeOpt.cs Select.cs Select.SpeedOpt.cs Select.SizeOpt.cs Iterator.cs Iterator.SpeedOpt.cs"
scratch=$(mktemp -d "${TMPDIR:-/tmp}/units-table.XXXXXX")
trap 'rm -rf "$scratch"' EXIT
dir=${UPSTREAM_DIR:-}
if [ -z "$dir" ]; then
  [ $# -gt 0 ] || { echo "usage: check-units-table.sh <branch>... (or UPSTREAM_DIR)" >&2; exit 2; }
  dir=$scratch/upstream
  for branch in "$@"; do
    sub=$dir/$(echo "$branch" | tr / _)
    mkdir -p "$sub"
    for f in $files; do
      url=$base/$branch/$path/$f
      if ! curl -fsS --max-time 60 -o "$sub/$f" "$url" 2>/dev/null; then
        sleep 3
        curl -fsS --max-time 60 -o "$sub/$f" "$url" || { echo "cannot fetch $url" >&2; exit 2; }
      fi
    done
  done
fi
pairs=$scratch/pairs
: > "$pairs"
branches=0
for sub in "$dir"/*/; do
  branches=$((branches + 1))
  label=$(basename "$sub")
  for f in "$sub"*.cs; do
    [ -f "$f" ] || continue
    grep -E '^[[:space:]]*([a-z]+[[:space:]]+)*class[[:space:]]+[A-Za-z_][A-Za-z0-9_]*' "$f" \
      | sed -E 's/^[[:space:]]*([a-z]+[[:space:]]+)*class[[:space:]]+([A-Za-z_][A-Za-z0-9_]*).*/\2/' \
      | grep -vx Enumerable | sed "s/\$/ $label/" >> "$pairs" || true
  done
done
if [ ! -s "$pairs" ]; then
  echo "no class declaration found in the files of $dir" >&2
  exit 2
fi
LC_ALL=C awk '{ print $1 }' "$pairs" | LC_ALL=C sort -u > "$scratch/classes"
awk -F'|' '
  /^\| Reference class \|/ { t = 1; next }
  t && /^\|/ { c = $2; gsub(/[ `]/, "", c); if (c !~ /^-+$/ && c != "") print c; next }
  t { t = 0 }
' "$doc" > "$scratch/rows"
if [ ! -s "$scratch/rows" ]; then
  echo "no '| Reference class |' table with rows in $doc" >&2
  exit 2
fi
LC_ALL=C sort "$scratch/rows" > "$scratch/table"
fail=0
for name in $(LC_ALL=C comm -13 "$scratch/table" "$scratch/classes"); do
  where=$(awk -v n="$name" '$1 == n { print $2 }' "$pairs" | LC_ALL=C sort -u | tr '\n' ' ')
  echo "upstream class $name (${where% }) has no row in the Reference class table of $doc" >&2
  fail=1
done
for name in $(LC_ALL=C sort -u "$scratch/table" | LC_ALL=C comm -23 - "$scratch/classes"); do
  echo "the Reference class table of $doc has a row for $name, which no upstream file declares" >&2
  fail=1
done
for name in $(LC_ALL=C uniq -d "$scratch/table"); do
  echo "the Reference class table of $doc has more than one row for $name" >&2
  fail=1
done
if [ "$fail" -ne 0 ]; then
  echo "units table check failed: update the Reference class table of $doc (or the branch list) and the unit table" >&2
  exit 1
fi
echo "units table: $(wc -l < "$scratch/classes" | tr -d ' ') upstream classes in $branches branch folders, each with one row, no row without a class"
