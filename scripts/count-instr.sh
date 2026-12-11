#!/usr/bin/env bash
# Runs a command under cachegrind and prints its instruction count (Ir, the I refs line), keeping stdout and stderr in the directory; usage: count-instr.sh <dir> <command...>.
set -euo pipefail
dir=$1; shift
rm -rf "$dir"
mkdir -p "$dir"
rc=0
valgrind --tool=cachegrind --cache-sim=no --cachegrind-out-file="$dir/cg.out.%p" "$@" > "$dir/stdout" 2> "$dir/stderr" || rc=$?
[ "$rc" -eq 0 ] || { echo "valgrind exited $rc: $*" >&2; tail -n 30 "$dir/stderr" >&2; exit 1; }
set -- "$dir"/cg.out.*
[ "$#" -eq 1 ] && [ -s "$1" ] || { echo "no single non-empty cachegrind out file in $dir" >&2; exit 1; }
ir=$(sed -n 's/.*I *refs: *//p' "$dir/stderr" | tr -d ,)
case $ir in ''|*[!0-9]*) echo "no I refs line in $dir/stderr" >&2; exit 1 ;; esac
echo "$ir"
