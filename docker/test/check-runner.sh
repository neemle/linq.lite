#!/bin/sh
set -eu
runner=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)/run.sh
if "$runner" unknown; then
    echo 'FAIL: unknown stage succeeded' >&2
    exit 1
fi
if LINQ_RUNNER_TEST_FAIL=1 "$runner" production; then
    echo 'FAIL: deliberately failing stage succeeded' >&2
    exit 1
else
    status=$?
    if [ "$status" -ne 42 ]; then
        echo "FAIL: expected intentional failure 42, got $status" >&2
        exit 1
    fi
fi
echo 'PASS: unknown and intentionally failing stages returned non-zero'
