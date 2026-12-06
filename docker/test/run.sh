#!/bin/sh
set -eu
usage() { echo "Usage: $0 {lint|unit|integration|production|security}" >&2; exit 2; }
[ "$#" -eq 1 ] || usage
case "$1" in
    lint|unit|integration|production|security) stage=$1 ;;
    *) usage ;;
esac
script_path=$(command -v "$0")
root=$(CDPATH= cd -- "${script_path%/*}/../.." && pwd)
. "$root/docker/test/lib.sh"
prepare_image
status=0
run_container /bin/sh /source/docker/test/stage.sh "$stage" || status=$?
exit "$status"
