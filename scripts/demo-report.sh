#!/usr/bin/env bash
# Checks the interception report of the demo builds against the scenarios of samples/Demo and the unit table: usage demo-report.sh <on.sarif> <off.sarif>.
set -euo pipefail
cd "$(dirname "$0")/.."
on=$1 off=$2 src=samples/Demo/Program.cs
fail=0 total=0
[ "$(grep -c '"ruleId": "LQL0001"' "$off" || true)" -eq 0 ] || { echo "demo report: the generator-off build reports intercepted chains" >&2; exit 1; }
seen=$(awk '/"ruleId"/ { r = $2; gsub(/[",]/, "", r) } /"startLine"/ { l = $2; gsub(/,/, "", l); print r, l }' "$on")
scenarios=$(grep -n '^ *new("' "$src" || true)
[ "$(printf '%s\n' "$scenarios" | grep -c .)" -eq "$(grep -c . samples/Demo/expected.txt)" ] || { echo "demo report: Program.cs and expected.txt list different scenarios" >&2; fail=1; }
while IFS=: read -r name _; do
  line=$(grep -n -F "new(\"$name\"," "$src" | cut -d: -f1)
  [ -n "$line" ] || { echo "demo report: scenario $name is not in Program.cs" >&2; fail=1; continue; }
  calls=$(sed -n "${line}p" "$src" | grep -o '\.[A-Za-z]*(' || true)
  parts=$(printf '%s\n' "$calls" | grep -Evc '^\.(Where|Select)\(|^$' || true)
  splits=$(printf '%s\n' "$calls" | grep -Ec '^\.(ToArray|Distinct)\(' || true)
  case $name in refused-*) refused=$parts ;; *) refused=$splits ;; esac
  got_on=$(printf '%s\n' "$seen" | grep -c "^LQL0001 $line\$" || true)
  got_re=$(printf '%s\n' "$seen" | grep -c "^LQL0002 $line\$" || true)
  [ "$got_on" -eq $((parts - refused)) ] && [ "$got_re" -eq "$refused" ] || { echo "demo report: $name (Program.cs line $line): $got_on intercepted, $got_re refused, expected $((parts - refused)) and $refused" >&2; fail=1; }
  total=$((total + parts))
done < samples/Demo/expected.txt
entries=$(printf '%s\n' "$seen" | grep -c . || true)
[ "$entries" -eq "$total" ] || { echo "demo report: $entries chains reported, the scenarios have $total" >&2; fail=1; }
while read -r op; do
  grep -q -F ".$op(" <<< "$scenarios" || { echo "demo report: $op of docs/units.md occurs in no scenario" >&2; fail=1; }
done < <(grep '^| State |' docs/units.md | awk -F'|' '{ for (i = 4; i < NF; i++) { gsub(/ /, "", $i); print $i } }')
[ "$fail" -eq 0 ] || exit 1
echo "demo report: $total chains, each reported as expected; every operator and terminal of docs/units.md has a scenario"
