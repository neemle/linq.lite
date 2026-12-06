#!/bin/sh
set -eu
if [ "$#" -ne 1 ]; then
    echo "Usage: $0 {lint|unit|integration|production|security}" >&2
    exit 2
fi
case "$1" in
    lint|unit|integration|production|security) stage=$1 ;;
    *) echo "Unknown stage: $1" >&2; exit 2 ;;
esac
root=$(CDPATH= cd -- "$(dirname -- "$0")/../.." && pwd)
image=linq-lite-test:10.0.100
docker build -q -t "$image" "$root/docker/test" >/dev/null
exec docker run --rm --network none \
    -e "LINQ_RUNNER_TEST_FAIL=${LINQ_RUNNER_TEST_FAIL:-0}" \
    -v "$root:/source:ro" "$image" /bin/sh /source/docker/test/stage.sh "$stage"
