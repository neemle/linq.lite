#!/usr/bin/env bash
# Checks the interception report and generated sources of the demo builds: demo-report.sh <on.sarif> <off.sarif>.
set -euo pipefail
cd "$(dirname "$0")/.."
on=$1 off=$2 srcs=(samples/Demo/*.cs)
fail=0 total=0 expect=0
# Skip, Take, Append, Prepend, Concat and the root calls are edges of no flat row, so they are named here.
ops=$( { grep -oE '(OperatorKind|TerminalKind)\.[A-Za-z]+' src/Emit/UnitRows.cs | sed 's/.*\.//'
  printf 'Skip\nTake\nAppend\nPrepend\nConcat\nRange\nRepeat\n'; } | sort -u | tr '\n' ' ')
[ "$(grep -c '"ruleId": "LQL0001"' "$off" || true)" -eq 0 ] ||
  { echo "demo report: the generator-off build reports intercepted chains" >&2; exit 1; }
seen=$(awk '
  /"ruleId"/ { r = $2; gsub(/[",]/, "", r) }
  /"uri"/ { u = $2; gsub(/[",]/, "", u); sub(/.*\//, "", u) }
  /"startLine"/ { l = $2; gsub(/,/, "", l); print r, u ":" l }
' "$on")
scenarios=$(grep -H -n '^ *new("' "${srcs[@]}" || true)
different="demo report: the sources of samples/Demo and expected.txt list different scenarios"
[ "$(printf '%s\n' "$scenarios" | grep -c .)" -eq "$(grep -c . samples/Demo/expected.txt)" ] ||
  { echo "$different" >&2; fail=1; }
while IFS=: read -r name _; do
  site=$(grep -H -n -F "new(\"$name\"," "${srcs[@]}" | head -n 1 || true)
  [ -n "$site" ] || { echo "demo report: scenario $name is not in a source of samples/Demo" >&2; fail=1; continue; }
  file=${site%%:*} line=${site#*:}; line=${line%%:*}
  line=$(awk -v n="$line" 'NR >= n && !/\($/ { print NR; exit }' "$file"); at=${file##*/}:$line
  all=0; case $name in refused-*) all=1 ;; esac
  calls=$(awk -v n="$line" 'NR == n { print; next } NR > n && /^ *\./ { print; next } NR > n { exit }' "$file" |
    grep -o '\.[A-Za-z]*(' | tr -d '.(' || true)
  read -r parts refused icalls bad <<< "$(printf '%s\n' "$calls" | awk -v ops="$ops" -v all=$all '
    BEGIN {
      split(ops, k, " ")
      for (i in k) { ok[k[i]] = 1; sub(/Predicate$/, "", k[i]); ok[k[i]] = 1 }
      ok["Distinct"] = 1
    }
    $0 == "" { next }
    !($0 in ok) && bad == "" { bad = $0 }
    { n++ }
    $0 != "Where" && $0 != "Select" && $0 != "Skip" && $0 != "Take" && $0 != "Append" && $0 != "Prepend" &&
    $0 != "Concat" && $0 != "Range" && $0 != "Repeat" {
      parts++; if (all || $0 == "Distinct") refused++; else icalls += n; n = 0 }
    END { print parts + 0, refused + 0, icalls + 0, (bad == "" ? "-" : bad) }')"
  [ "$bad" = - ] ||
    { echo "demo report: scenario line $at has an unexpected call $bad; scenario lines hold only the chain" >&2
      fail=1; continue; }
  [ "$all" -eq 1 ] || ! grep -qx Distinct <<< "$calls" || {
    echo "demo report: scenario $name has a Distinct, and Distinct parts are refused, as are the parts after a" \
      "Distinct; name such a scenario refused-" >&2
    fail=1
    continue
  }
  got_on=$(printf '%s\n' "$seen" | grep -c "^LQL0001 $at\$" || true)
  got_re=$(printf '%s\n' "$seen" | grep -c "^LQL0002 $at\$" || true)
  [ "$got_on" -eq $((parts - refused)) ] && [ "$got_re" -eq "$refused" ] || {
    echo "demo report: $name ($at): $got_on intercepted, $got_re refused, expected $((parts - refused)) and $refused" \
      "(Distinct parts are refused, and so are the parts after a Distinct)" >&2
    fail=1
  }
  total=$((total + parts)) expect=$((expect + icalls))
done < samples/Demo/expected.txt
entries=$(printf '%s\n' "$seen" | grep -c . || true)
[ "$entries" -eq "$total" ] || { echo "demo report: $entries chains reported, the scenarios have $total" \
  "(an unexpected extra entry; scenario lines hold only the chain)" >&2; fail=1; }
made=$( { grep -rho 'InterceptsLocation(' "$(dirname "$on")/gen" 2>/dev/null || true; } | wc -l | tr -d ' ')
[ "$made" -eq "$expect" ] || { echo "demo report: $made InterceptsLocation attributes in the generated sources," \
  "the intercepted chains of the report have $expect calls" >&2; fail=1; }
for op in $ops; do
  pat="\\.$op\\("
  case $op in *Predicate) pat="\\.${op%Predicate}\\([^)]" ;; esac
  case " $ops " in *" ${op}Predicate "*) pat="\\.$op\\(\\)" ;; esac
  case $op in *Seed) pat="\\.${op%Seed}\\(" ;; *Selector) pat="\\.${op%Selector}\\(" ;; esac
  case $op in *Indexed) pat="\\.${op%Indexed}\\(\\([a-z]+, [a-z]+\\)" ;; esac
  grep -q -E "$pat" <<< "$scenarios" || { echo "demo report: $op of the unit table occurs in no scenario" >&2; fail=1; }
done
[ "$fail" -eq 0 ] || exit 1
echo "demo report: $total chains, each reported as expected; $made interceptors generated;" \
  "every operator and terminal of the unit table has a scenario"
