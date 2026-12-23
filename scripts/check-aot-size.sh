#!/usr/bin/env bash
# Puts both sizes of a demo-aot.sh log in the job summary, fails only without them: check-aot-size.sh <channel> <log>.
set -euo pipefail
channel=${1:?usage: check-aot-size.sh <channel> <log>}
log=${2:?usage: check-aot-size.sh <channel> <log>}
channel=${channel%.x}
bytes() {
  local v
  v=$(awk -v p="$channel $1:" 'index($0, p) == 1 {
    for (i = 1; i <= NF; i++) if ($i ~ /^bytes=/) print substr($i, 7) }' "$log")
  case $v in ''|*[!0-9]*) echo "$channel $1: no single bytes= value in $log" >&2; exit 1 ;; esac
  echo "$v"
}
off=$(bytes off)
on=$(bytes on)
ratio=$(awk -v a="$off" -v b="$on" 'BEGIN { printf "%.4f", b / a }')
printf '### %s: static NativeAOT binary size in bytes (size-optimised, musl)\n\n'\
'| generator off | generator on | on/off |\n|---|---|---|\n| %s | %s | %s |\n' \
  "$channel" "$off" "$on" "$ratio" | tee -a "${GITHUB_STEP_SUMMARY:-/dev/null}"
