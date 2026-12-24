#!/usr/bin/env bash
# Oracle with the generator off and on in JIT, fails on a record or report difference: oracle.sh [<i>/<n>]; ORACLE_OUT.
set -euo pipefail
cd "$(dirname "$0")/.."
work=${ORACLE_OUT:-$(mktemp -d)}
[ -n "${ORACLE_OUT-}" ] || trap 'rm -rf "$work"' EXIT
mkdir -p "$work"
gen=$(dotnet run --project tests/Oracle/Gen -c Release -- ${1:+--shard "$1"}) ||
  { printf '%s\n' "$gen" | grep -E '^(coverage|sampling)' >&2 || true; exit 1; }
printf '%s\n' "$gen" > "$work/gen.txt"
printf '%s\n' "$gen" | grep -E '^(coverage|sampling|mode)' || true
read -r chains interceptors intercepted refused records <<< "$(printf '%s\n' "$gen" | tail -n 1)"
[ "$chains" -gt 0 ] || { echo "the generator printed no chains" >&2; exit 1; }
oracle() {
  scripts/consumer.sh tests/Oracle/Run Run "$1" "$2" "$work/$1" -p:ErrorLog="$work/$1/report.sarif"
  echo "$1: built, ${SECONDS} s since start"
  dotnet "$work/$1/bin/Run.dll" > "$work/$1/output.txt" 2> "$work/$1/switch.txt" ||
    { cat "$work/$1/switch.txt" >&2; exit 1; }
  grep -qx 'System.Linq.Enumerable.IsSizeOptimized=False' "$work/$1/switch.txt" ||
    { cat "$work/$1/switch.txt" >&2; echo "$1: the run did not see the speed-optimised System.Linq" >&2; exit 1; }
  echo "$1: run ended, ${SECONDS} s since start"
  lines=$(wc -l < "$work/$1/output.txt" | tr -d ' ')
  echo "$1: $lines records, $records expected"
  [ "$lines" -eq "$records" ] || { echo "$1: records differ from the number printed by the generator" >&2; exit 1; }
}
oracle off false
oracle on true
report=$work/on/report.sarif
[ -s "$report" ] ||
  { echo "on: the build wrote no report at $report," \
      "check that ErrorLog is set and the report diagnostics are enabled" >&2
    exit 1; }
listed=$(grep -c '"ruleId": "LQL0001"' "$report" || true) refusals=$(grep -c '"ruleId": "LQL0002"' "$report" || true)
links=$( { grep -o '"message": "Intercepted [A-Za-z.]*' "$report" || true; } |
  awk '{ n += split($3, p, ".") } END { print n + 0 }')
# The report names the links of a chain; the call that is its root (Range, Repeat) has an interceptor of its own.
roots=$( { grep -rhoE ' (Range|Repeat)_[0-9]+\(' "$work/on/gen" || true; } | wc -l | tr -d ' ')
if [ "$listed" -ne "$intercepted" ] || [ "$refusals" -ne "$refused" ] ||
  [ $((links + roots)) -ne "$interceptors" ]; then
  echo "on: the report lists $listed intercepted chains with $links links, $roots root calls and $refusals refused," \
    "the table expects $intercepted with $interceptors and $refused" >&2
  grep -o '"message": "Refused .*' "$report" | sort | uniq -c >&2 || true
  exit 1
fi
expected=$(printf '%s\n' "$gen" | sed -n 's/^refused //p' | LC_ALL=C sort)
actual=$( { grep -oE '"message": "Refused \[[A-Za-z]*\] [A-Za-z.]*( at link [A-Za-z]*)?' "$report" || true; } |
  sed -E 's/.*Refused \[([A-Za-z]*)\] ([A-Za-z.]*)( at link ([A-Za-z]*))?$/\1 \2 \4/; s/ $/ -/' |
  LC_ALL=C sort | uniq -c | awk '{ print $2 " " $3 " " $4 " " $1 }' | LC_ALL=C sort)
if [ "$expected" != "$actual" ]; then
  echo "on: the refused chains of the report differ from the generator expectation (reason, chain, link, count)" >&2
  diff <(printf '%s\n' "$expected") <(printf '%s\n' "$actual") >&2 || true
  exit 1
fi
calls=$(grep -rho "InterceptsLocation(" "$work/on/gen" | wc -l | tr -d ' ')
[ "$calls" -eq "$interceptors" ] ||
  { echo "on: $calls interceptors for $interceptors expected by the table" >&2; exit 1; }
echo "on: $calls interceptors, the report lists $listed chains intercepted and $refusals refused"
off=$work/off/output.txt on=$work/on/output.txt
if ! cmp -s "$off" "$on"; then
  line=$( { cmp "$off" "$on" || true; } | sed 's/.*line //')
  echo "first differing record: $(sed -n "${line}p" "$off" | cut -f1)" >&2
  sed -n "${line}p" "$off" | sed 's/^/off: /' >&2
  sed -n "${line}p" "$on" | sed 's/^/on:  /' >&2
  exit 1
fi
echo "oracle: off and on identical"
