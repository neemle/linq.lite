#!/usr/bin/env bash
# Checks the interception report and the generated sources of the demo builds against the scenarios of samples/Demo and the unit table: usage demo-report.sh <on.sarif> <off.sarif>.
set -euo pipefail
cd "$(dirname "$0")/.."
on=$1 off=$2 src=samples/Demo/Program.cs
fail=0 total=0 expect=0
ops=$(grep '^| State |' docs/units.md | awk -F'|' '{ for (i = 4; i < NF; i++) { gsub(/ /, "", $i); printf "%s ", $i } }')
[ "$(grep -c '"ruleId": "LQL0001"' "$off" || true)" -eq 0 ] || { echo "demo report: the generator-off build reports intercepted chains" >&2; exit 1; }
seen=$(awk '/"ruleId"/ { r = $2; gsub(/[",]/, "", r) } /"startLine"/ { l = $2; gsub(/,/, "", l); print r, l }' "$on")
scenarios=$(grep -n '^ *new("' "$src" || true)
[ "$(printf '%s\n' "$scenarios" | grep -c .)" -eq "$(grep -c . samples/Demo/expected.txt)" ] || { echo "demo report: Program.cs and expected.txt list different scenarios" >&2; fail=1; }
while IFS=: read -r name _; do
  line=$(grep -n -F "new(\"$name\"," "$src" | cut -d: -f1)
  [ -n "$line" ] || { echo "demo report: scenario $name is not in Program.cs" >&2; fail=1; continue; }
  all=0; case $name in refused-*) all=1 ;; esac
  calls=$(sed -n "${line}p" "$src" | grep -o '\.[A-Za-z]*(' | tr -d '.(' || true)
  read -r parts refused icalls bad <<< "$(printf '%s\n' "$calls" | awk -v ops="$ops" -v all=$all '
    BEGIN { split(ops, k, " "); for (i in k) ok[k[i]] = 1; ok["ToArray"] = ok["Distinct"] = 1 }
    $0 == "" { next }
    !($0 in ok) && bad == "" { bad = $0 }
    { n++ }
    $0 != "Where" && $0 != "Select" { parts++; if (all || $0 == "ToArray" || $0 == "Distinct") refused++; else icalls += n; n = 0 }
    END { print parts + 0, refused + 0, icalls + 0, (bad == "" ? "-" : bad) }')"
  [ "$bad" = - ] || { echo "demo report: scenario line $line has an unexpected call $bad; scenario lines hold only the chain" >&2; fail=1; continue; }
  [ "$all" -eq 1 ] || ! grep -qx Distinct <<< "$calls" || { echo "demo report: scenario $name has a Distinct, and Distinct and ToArray parts are refused, as are the parts after a Distinct; name such a scenario refused-" >&2; fail=1; continue; }
  got_on=$(printf '%s\n' "$seen" | grep -c "^LQL0001 $line\$" || true)
  got_re=$(printf '%s\n' "$seen" | grep -c "^LQL0002 $line\$" || true)
  [ "$got_on" -eq $((parts - refused)) ] && [ "$got_re" -eq "$refused" ] || { echo "demo report: $name (Program.cs line $line): $got_on intercepted, $got_re refused, expected $((parts - refused)) and $refused (ToArray and Distinct parts are refused, and so are the parts after a Distinct)" >&2; fail=1; }
  total=$((total + parts)) expect=$((expect + icalls))
done < samples/Demo/expected.txt
entries=$(printf '%s\n' "$seen" | grep -c . || true)
[ "$entries" -eq "$total" ] || { echo "demo report: $entries chains reported, the scenarios have $total (an unexpected extra entry; scenario lines hold only the chain)" >&2; fail=1; }
made=$( { grep -rho 'InterceptsLocation(' "$(dirname "$on")/gen" 2>/dev/null || true; } | wc -l | tr -d ' ')
[ "$made" -eq "$expect" ] || { echo "demo report: $made InterceptsLocation attributes in the generated sources, the intercepted chains of the report have $expect calls" >&2; fail=1; }
for op in $ops; do
  grep -q -F ".$op(" <<< "$scenarios" || { echo "demo report: $op of docs/units.md occurs in no scenario" >&2; fail=1; }
done
[ "$fail" -eq 0 ] || exit 1
echo "demo report: $total chains, each reported as expected; $made interceptors generated; every operator and terminal of docs/units.md has a scenario"
