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
    # Container 1 runs as root with every capability dropped, so it has no CAP_DAC_OVERRIDE and can use only a directory it is permitted
    # to as an ordinary user. The invoker may be a non-root user (hosted Linux runners), for whom mktemp's own 0700 directory is unusable by
    # container root. Only the LEAF mounted into the container is mode 0777; it sits inside a 0700 parent owned by the invoker, which no other
    # local user can enter, create in, or pre-create, and the container sees nothing above the leaf.
    results_parent=$(mktemp -d "${TMPDIR:-/tmp}/linq12.XXXXXXXX") || { echo 'runner: cannot create results directory' >&2; exit 1; }
    cleanup_results() {
        rm -rf "$results_parent" 2> /dev/null || :
        if [ -e "$results_parent" ]; then echo "runner: results directory not removed: $results_parent" >&2; fi
    }
    trap cleanup_results EXIT
    trap 'exit 130' HUP INT TERM
    results=$results_parent/results
    mkdir -m 0777 "$results" || { echo 'runner: cannot create results directory' >&2; exit 1; }
    results_path=/tmp/results-${results_parent##*/}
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
