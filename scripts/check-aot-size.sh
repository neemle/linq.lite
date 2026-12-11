#!/usr/bin/env bash
# Reads the log of demo-aot.sh <channel> both, puts both binary sizes in the job summary and fails when the generator-on binary is larger than the generator-off one times the tolerance; usage: check-aot-size.sh <channel> <log>; env AOT_SIZE_TOLERANCE.
set -euo pipefail
channel=${1:?usage: check-aot-size.sh <channel> <log>}
log=${2:?usage: check-aot-size.sh <channel> <log>}
channel=${channel%.x}
tolerance=${AOT_SIZE_TOLERANCE:-1.01}
bytes() {
  local v
  v=$(awk -v p="$channel $1:" 'index($0, p) == 1 { for (i = 1; i <= NF; i++) if ($i ~ /^bytes=/) print substr($i, 7) }' "$log")
  case $v in ''|*[!0-9]*) echo "$channel $1: no single bytes= value in $log" >&2; exit 1 ;; esac
  echo "$v"
}
off=$(bytes off)
on=$(bytes on)
ratio=$(awk -v a="$off" -v b="$on" 'BEGIN { printf "%.4f", b / a }')
printf '### %s: static NativeAOT binary size in bytes (size-optimised, musl)\n\n| generator off | generator on | on/off | tolerance |\n|---|---|---|---|\n| %s | %s | %s | %s |\n' "$channel" "$off" "$on" "$ratio" "$tolerance" | tee -a "${GITHUB_STEP_SUMMARY:-/dev/null}"
if awk -v a="$off" -v b="$on" -v t="$tolerance" 'BEGIN { exit !(b > a * t) }'; then
  echo "FAIL $channel: generator-on binary is $on bytes, more than the generator-off $off bytes x $tolerance (ratio $ratio)" >&2
  exit 1
fi
