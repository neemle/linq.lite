#!/bin/sh
set -eu
usage() { echo "Usage: $0 {lint|unit|integration|production|security}" >&2; exit 2; }
[ "$#" -eq 1 ] || usage
case "$1" in
    lint|unit|integration|production|security) stage=$1 ;;
    *) usage ;;
esac
case "$0" in
    */*) script_dir=${0%/*} ;;
    *) if [ -f "$0" ]; then script_dir=.; else script_path=$(command -v "$0"); script_dir=${script_path%/*}; fi ;;
esac
root=$(CDPATH= cd -- "$script_dir/../.." && pwd)
. "$root/docker/test/lib.sh"
prepare_image
if [ "$stage" = unit ] || [ "$stage" = security ]; then
    results=$(mktemp -d "${TMPDIR:-/tmp}/linq12.XXXXXXXX") || { echo 'runner: cannot create results directory' >&2; exit 1; }
    trap 'rm -rf "$results"' EXIT
    trap 'exit 130' HUP INT TERM
    results_path=/tmp/results-${results##*/}
fi
status=0
if [ "$stage" = unit ] || [ "$stage" = security ]; then
    output=$(run_results_container /bin/sh /source/docker/test/stage.sh "$stage" "$results_path") || status=$?
else
    output=$(run_container /bin/sh /source/docker/test/stage.sh "$stage") || status=$?
fi
[ -z "$output" ] || printf '%s\n' "$output"
case "$status" in
    125|126|127)
        case "$output" in
            RUNNER-STAGE-START|"RUNNER-STAGE-START
"*) ;;
            *) echo "runner: docker run failed (exit $status)" >&2 ;;
        esac
        ;;
esac
if [ "$status" -eq 0 ]; then
    case "$stage" in
        unit) check_results trx-verified || { status=$?; echo 'runner: result verification failed' >&2; } ;;
        security) check_results packages || { status=$?; echo 'runner: result verification failed' >&2; } ;;
    esac
fi
exit "$status"
